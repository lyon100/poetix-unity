using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Poetix.Core
{

    /// <summary>
    /// Manages the runtime state of all blackboard variables for a single simulation session.
    /// Variables are initialized from the story's blackboard definitions and can be mutated
    /// by line and choice results. Raises <see cref="OnVarChanged"/> after every mutation.
    /// </summary>
    public class RuntimeBlackboard
    {
        private readonly Dictionary<string, StoryVarMeta> _metadata = new(StringComparer.Ordinal);
        private readonly Dictionary<string, StoryValue> _values = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _varIdByName = new(StringComparer.OrdinalIgnoreCase);
        private readonly SimulatorOptions _options;

        private static readonly Regex TemplateRegex = new(@"\{\{\s*([^}]+?)\s*\}\}", RegexOptions.Compiled);

        /// <summary>Raised after a variable's value has changed.</summary>
        public event Action<OnVarChangedDetails>? OnVarChanged;

        // Internal type metadata – not part of the public API.
        private class StoryVarMeta
        {
            public string Id { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public StoryVarType ExpectedType { get; set; }
        }

        /// <summary>
        /// Initializes the blackboard from a collection of story variable definitions.
        /// </summary>
        /// <param name="initialVars">The variable definitions from the parsed story JSON.</param>
        /// <param name="options">Simulator options controlling strict-mode behavior and diagnostic routing.</param>
        public RuntimeBlackboard(IEnumerable<StoryVar> initialVars, SimulatorOptions? options = null)
        {
            _options = options ?? new SimulatorOptions();

            if (initialVars == null) return;

            foreach (var v in initialVars)
            {
                if (string.IsNullOrWhiteSpace(v.Id))
                {
                    LogDiagnostic(DiagnosticLevel.Warning, "Found a blackboard variable with missing ID.");
                    continue;
                }

                StoryVarType expectedType;
                if (!EnumHelpers.TryParseStoryVarType(v.Value?.Type, out expectedType))
                {
                    string message = $"Error parsing StoryVarType for var '{v.Name}' ({v.Id}): Invalid type '{v.Value?.Type}'";
                    expectedType = FailWithFallback(
                        DiagnosticLevel.Error,
                        message,
                        StoryVarType.String,
                        () => new FormatException(message),
                        v.Id);
                }

                _metadata[v.Id] = new StoryVarMeta
                {
                    Id = v.Id,
                    Name = v.Name,
                    ExpectedType = expectedType
                };

                if (!string.IsNullOrWhiteSpace(v.Name))
                {
                    if (_varIdByName.TryGetValue(v.Name, out var existingId))
                    {
                        LogDiagnostic(DiagnosticLevel.Warning, $"Duplicate blackboard variable name '{v.Name}' detected for IDs '{existingId}' and '{v.Id}'. The former will be shadowed.", v.Id);
                    }
                    _varIdByName[v.Name] = v.Id;
                }

                if (!StoryValue.TryFromJsonElement(v.Value?.Value ?? default, expectedType, out var initialValue))
                {
                    var fallback = expectedType == StoryVarType.Number ? new StoryValue(0.0) :
                                   expectedType == StoryVarType.Boolean ? new StoryValue(false) :
                                   new StoryValue(string.Empty);

                    string message = $"Error parsing default value for var '{v.Name}' ({v.Id})";
                    initialValue = FailWithFallback(
                        DiagnosticLevel.Error,
                        message,
                        fallback,
                        () => new FormatException(message),
                        v.Id);
                }

                _values[v.Id] = initialValue;
            }
        }

        /// <summary>Returns <see langword="true"/> when a variable with the given <paramref name="idOrName"/> is registered.</summary>
        public bool Contains(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return false;
            return _metadata.ContainsKey(idOrName) || _varIdByName.ContainsKey(idOrName);
        }

        /// <summary>
        /// Resolves an input identifier that may be either a variable ID or a human-readable variable Name.
        /// </summary>
        public string ResolveVarId(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return idOrName;
            if (_metadata.ContainsKey(idOrName)) return idOrName;
            if (_varIdByName.TryGetValue(idOrName, out var resolvedId)) return resolvedId;
            return idOrName;
        }

        /// <summary>
        /// Returns the human-readable name of the variable with the given <paramref name="idOrName"/>.
        /// Falls back to returning <paramref name="idOrName"/> itself in non-strict mode when the variable is not found.
        /// </summary>
        public string GetVarName(string idOrName)
        {
            string id = ResolveVarId(idOrName);
            if (_metadata.TryGetValue(id, out var meta))
                return meta.Name;

            string message = $"Story variable '{idOrName}' was not found.";
            return FailWithFallback(
                DiagnosticLevel.Error,
                message,
                idOrName,
                () => new KeyNotFoundException(message),
                idOrName);
        }

        /// <summary>
        /// Returns the declared <see cref="StoryVarType"/> of the variable with the given <paramref name="idOrName"/>.
        /// Falls back to <see cref="StoryVarType.String"/> in non-strict mode when the variable is not found.
        /// </summary>
        public StoryVarType GetVarType(string idOrName)
        {
            string id = ResolveVarId(idOrName);
            if (_metadata.TryGetValue(id, out var meta))
                return meta.ExpectedType;

            string message = $"Story variable '{idOrName}' was not found.";
            return FailWithFallback(
                DiagnosticLevel.Error,
                message,
                StoryVarType.String,
                () => new KeyNotFoundException(message),
                idOrName);
        }

        /// <summary>
        /// Returns the current <see cref="StoryValue"/> of the variable with the given <paramref name="idOrName"/>.
        /// Falls back to an empty string value in non-strict mode when the variable is not found.
        /// </summary>
        public StoryValue GetValue(string idOrName)
        {
            string id = ResolveVarId(idOrName);
            if (_values.TryGetValue(id, out var val))
                return val;

            string message = $"Story variable '{idOrName}' was not found.";
            return FailWithFallback(
                DiagnosticLevel.Error,
                message,
                new StoryValue(string.Empty),
                () => new KeyNotFoundException(message),
                idOrName);
        }

        /// <summary>
        /// Tries to get the current <see cref="StoryValue"/> of a variable matching by name (case-insensitive).
        /// </summary>
        public bool TryGetValueByName(string varName, out StoryValue value)
        {
            if (_varIdByName.TryGetValue(varName, out var id) && _values.TryGetValue(id, out value))
            {
                return true;
            }
            value = default;
            return false;
        }

        /// <summary>
        /// Tries to get the current <see cref="StoryValue"/> of a variable matching by ID or name.
        /// </summary>
        public bool TryGetValue(string idOrName, out StoryValue value)
        {
            if (string.IsNullOrEmpty(idOrName))
            {
                value = default;
                return false;
            }
            string id = ResolveVarId(idOrName);
            return _values.TryGetValue(id, out value);
        }

        /// <summary>
        /// Replaces all occurrences of {{var_name}} in the template with the variable's current runtime value.
        /// </summary>
        public string FormatTemplateText(string? template)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;
            if (!template.Contains("{{")) return template;

            return TemplateRegex.Replace(template, match =>
            {
                string idOrName = match.Groups[1].Value.Trim();
                if (TryGetValueByName(idOrName, out var val))
                {
                    return val.ToString();
                }

                if (_values.TryGetValue(idOrName, out val))
                {
                    return val.ToString();
                }

                string message = $"Could not find variable named '{idOrName}' for text formatting template.";
                return FailWithFallback(
                    DiagnosticLevel.Warning,
                    message,
                    match.Value,
                    () => new KeyNotFoundException(message));
            });
        }

        /// <summary>
        /// Sets the variable to a typed <see cref="StoryValue"/>.
        /// Performs type coercion for numeric variables receiving a string representation.
        /// Raises <see cref="OnVarChanged"/> if the assignment succeeds and <paramref name="notify"/> is true.
        /// </summary>
        /// <param name="idOrName">The variable ID or human-readable Name.</param>
        /// <param name="newValue">The new value to assign.</param>
        /// <param name="notify">Whether to raise the <see cref="OnVarChanged"/> event. Pass false during state restoration.</param>
        public void SetValue(string idOrName, StoryValue newValue, bool notify = true)
        {
            string id = ResolveVarId(idOrName);
            if (!_metadata.TryGetValue(id, out var meta))
            {
                string message = $"Cannot set value for unknown variable '{idOrName}'.";
                ReportError(message, () => new KeyNotFoundException(message), idOrName);
                return;
            }

            if (newValue.Type != meta.ExpectedType)
            {
                if (meta.ExpectedType == StoryVarType.Number && newValue.Type == StoryVarType.String)
                {
                    if (double.TryParse(newValue.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedNum))
                    {
                        newValue = new StoryValue(parsedNum);
                    }
                    else
                    {
                        string message = $"Cannot assign string '{newValue.StringValue}' to numeric variable '{meta.Name}'.";
                        newValue = FailWithFallback(
                            DiagnosticLevel.Error,
                            message,
                            new StoryValue(0.0),
                            () => new InvalidOperationException(message),
                            id);
                    }
                }
                else
                {
                    string message = $"Type mismatch: cannot assign {newValue.Type} to variable '{meta.Name}' of type {meta.ExpectedType}.";
                    ReportError(
                        message,
                        () => new InvalidOperationException(message),
                        id);
                    return;
                }
            }

            _values.TryGetValue(id, out var prevValue);
            _values[id] = newValue;

            if (notify)
            {
                OnVarChanged?.Invoke(new OnVarChangedDetails
                {
                    Id = id,
                    Name = meta.Name,
                    NewValue = newValue,
                    PrevValue = prevValue
                });
            }
        }

        /// <summary>
        /// Sets the variable to a raw CLR value, converting it to the variable's declared type.
        /// Useful for initializing variables from save-game data or external sources.
        /// </summary>
        /// <param name="idOrName">The variable ID or human-readable Name.</param>
        /// <param name="rawValue">The raw value to convert and assign.</param>
        /// <param name="notify">Whether to raise the <see cref="OnVarChanged"/> event.</param>
        public void SetValueRaw(string idOrName, object? rawValue, bool notify = true)
        {
            string id = ResolveVarId(idOrName);
            if (!_metadata.TryGetValue(id, out var meta))
            {
                string message = $"Cannot set raw value for unknown variable '{idOrName}'.";
                ReportError(message, () => new KeyNotFoundException(message), idOrName);
                return;
            }

            if (!StoryValue.TryFromRaw(rawValue, meta.ExpectedType, out var sv))
            {
                string message = $"Failed converting raw value '{rawValue}' for variable '{meta.Name}' to {meta.ExpectedType}";
                ReportError(message, () => new FormatException(message), id);
                return;
            }

            SetValue(id, sv, notify);
        }

        /// <summary>Returns a snapshot of all variables and their current values.</summary>
        public List<StoryVarSnapshot> GetSnapshots()
        {
            var list = new List<StoryVarSnapshot>(_metadata.Count);
            foreach (var kvp in _metadata)
            {
                var val = _values.TryGetValue(kvp.Key, out var currentVal) ? currentVal : default;
                list.Add(new StoryVarSnapshot
                {
                    Id = kvp.Key,
                    Name = kvp.Value.Name,
                    Type = kvp.Value.ExpectedType,
                    Value = val
                });
            }
            return list;
        }

        private T FailWithFallback<T>(DiagnosticLevel level, string message, T fallback, Func<Exception> exceptionFactory, string? storyVarId = null)
        {
            LogDiagnostic(level, message, storyVarId);
            if (_options.StrictMode)
            {
                throw exceptionFactory();
            }
            return fallback;
        }

        private bool ReportError(string message, Func<Exception> exceptionFactory, string? storyVarId = null)
        {
            LogDiagnostic(DiagnosticLevel.Error, message, storyVarId);
            if (_options.StrictMode)
            {
                throw exceptionFactory();
            }
            return false;
        }

        private void LogDiagnostic(DiagnosticLevel level, string message, string? storyVarId = null)
            => _options.DiagnosticLogger?.Invoke(new SimulatorDiagnostic(level, message, storyVarId: storyVarId));
    }
}
