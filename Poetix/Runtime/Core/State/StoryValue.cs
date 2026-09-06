using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Poetix.Core
{

    /// <summary>
    /// An immutable, discriminated-union value type that holds a story variable's runtime value.
    /// Exactly one of <see cref="NumberValue"/>, <see cref="StringValue"/>, or <see cref="BoolValue"/>
    /// is meaningful, depending on <see cref="Type"/>.
    /// </summary>
    [JsonConverter(typeof(StoryValueJsonConverter))]
    public readonly struct StoryValue : IEquatable<StoryValue>
    {
        /// <summary>Gets the data type of this value.</summary>
        public StoryVarType Type { get; }

        /// <summary>Gets the numeric value when <see cref="Type"/> is <see cref="StoryVarType.Number"/>.</summary>
        public double NumberValue { get; }

        /// <summary>Gets the string value when <see cref="Type"/> is <see cref="StoryVarType.String"/>.</summary>
        public string? StringValue { get; }

        /// <summary>Gets the boolean value when <see cref="Type"/> is <see cref="StoryVarType.Boolean"/>.</summary>
        public bool BoolValue { get; }

        /// <summary>Initialises a <see cref="StoryValue"/> of type <see cref="StoryVarType.Number"/>.</summary>
        public StoryValue(double value)
        {
            Type = StoryVarType.Number;
            NumberValue = value;
            StringValue = null;
            BoolValue = false;
        }

        /// <summary>Initialises a <see cref="StoryValue"/> of type <see cref="StoryVarType.String"/>.</summary>
        public StoryValue(string value)
        {
            Type = StoryVarType.String;
            NumberValue = 0;
            StringValue = value ?? string.Empty;
            BoolValue = false;
        }

        /// <summary>Initialises a <see cref="StoryValue"/> of type <see cref="StoryVarType.Boolean"/>.</summary>
        public StoryValue(bool value)
        {
            Type = StoryVarType.Boolean;
            NumberValue = 0;
            StringValue = null;
            BoolValue = value;
        }

        /// <summary>Creates a <see cref="StoryValue"/> of type <see cref="StoryVarType.Number"/>.</summary>
        public static StoryValue FromNumber(double val) => new(val);

        /// <summary>Creates a <see cref="StoryValue"/> of type <see cref="StoryVarType.String"/>.</summary>
        public static StoryValue FromString(string val) => new(val);

        /// <summary>Creates a <see cref="StoryValue"/> of type <see cref="StoryVarType.Boolean"/>.</summary>
        public static StoryValue FromBool(bool val) => new(val);

        /// <summary>
        /// Converts an arbitrary CLR object into a <see cref="StoryValue"/>, optionally coercing
        /// it to match a target type.
        /// </summary>
        /// <param name="rawValue">The raw value to convert.</param>
        /// <param name="targetType">When provided, the value is coerced to this type.</param>
        /// <param name="strict">
        /// When <see langword="true"/>, throws on conversion failure.
        /// When <see langword="false"/>, returns a zero/empty/false default.
        /// </param>
        public static StoryValue FromRaw(object? rawValue, StoryVarType? targetType = null, bool strict = true)
        {
            if (rawValue is null)
            {
                return targetType switch
                {
                    StoryVarType.Number => new StoryValue(0.0),
                    StoryVarType.Boolean => new StoryValue(false),
                    _ => new StoryValue(string.Empty)
                };
            }

            if (rawValue is StoryValue sv)
            {
                if (targetType.HasValue && sv.Type != targetType.Value)
                {
                    return ConvertType(sv, targetType.Value, strict);
                }
                return sv;
            }

            if (rawValue is JsonElement jsonElement)
            {
                return FromJsonElement(jsonElement, targetType, strict);
            }

            if (targetType.HasValue)
            {
                switch (targetType.Value)
                {
                    case StoryVarType.Number:
                        if (rawValue is double dVal) return new StoryValue(dVal);
                        if (rawValue is float fVal) return new StoryValue(fVal);
                        if (rawValue is int iVal) return new StoryValue(iVal);
                        if (rawValue is long lVal) return new StoryValue(lVal);
                        if (double.TryParse(rawValue.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                            return new StoryValue(d);
                        if (strict)
                            throw new FormatException($"Cannot parse value '{rawValue}' of type {rawValue.GetType().Name} to {nameof(StoryVarType.Number)}.");
                        return new StoryValue(0.0);

                    case StoryVarType.Boolean:
                        if (rawValue is bool bVal) return new StoryValue(bVal);
                        if (bool.TryParse(rawValue.ToString(), out bool b))
                            return new StoryValue(b);
                        if (strict)
                            throw new FormatException($"Cannot parse value '{rawValue}' of type {rawValue.GetType().Name} to {nameof(StoryVarType.Boolean)}.");
                        return new StoryValue(false);

                    case StoryVarType.String:
                        return new StoryValue(rawValue.ToString() ?? string.Empty);
                }
            }

            if (rawValue is double d2) return new StoryValue(d2);
            if (rawValue is float f2) return new StoryValue(f2);
            if (rawValue is int i2) return new StoryValue(i2);
            if (rawValue is long l2) return new StoryValue(l2);
            if (rawValue is bool b2) return new StoryValue(b2);
            if (rawValue is string s2)
            {
                if (double.TryParse(s2, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedD))
                    return new StoryValue(parsedD);
                if (bool.TryParse(s2, out bool parsedB))
                    return new StoryValue(parsedB);
                return new StoryValue(s2);
            }

            return new StoryValue(rawValue.ToString() ?? string.Empty);
        }

        /// <summary>
        /// Converts a <see cref="JsonElement"/> into a <see cref="StoryValue"/>,
        /// optionally coercing it to a target type.
        /// </summary>
        /// <param name="element">The JSON element to convert.</param>
        /// <param name="targetType">When provided, the element is coerced to this type.</param>
        /// <param name="strict">
        /// When <see langword="true"/>, throws on conversion failure.
        /// When <see langword="false"/>, returns a zero/empty/false default.
        /// </param>
        public static StoryValue FromJsonElement(JsonElement element, StoryVarType? targetType = null, bool strict = true)
        {
            if (element.ValueKind == JsonValueKind.Undefined || element.ValueKind == JsonValueKind.Null)
            {
                return targetType switch
                {
                    StoryVarType.Number => new StoryValue(0.0),
                    StoryVarType.Boolean => new StoryValue(false),
                    _ => new StoryValue(string.Empty)
                };
            }

            if (targetType.HasValue)
            {
                switch (targetType.Value)
                {
                    case StoryVarType.Number:
                        if (element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double num))
                            return new StoryValue(num);
                        if (element.ValueKind == JsonValueKind.String && double.TryParse(element.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedNum))
                            return new StoryValue(parsedNum);
                        if (strict)
                            throw new FormatException($"JSON element '{element.GetRawText()}' cannot be converted to number.");
                        return new StoryValue(0.0);

                    case StoryVarType.Boolean:
                        if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
                            return new StoryValue(element.GetBoolean());
                        if (element.ValueKind == JsonValueKind.String && bool.TryParse(element.GetString(), out bool parsedBool))
                            return new StoryValue(parsedBool);
                        if (strict)
                            throw new FormatException($"JSON element '{element.GetRawText()}' cannot be converted to boolean.");
                        return new StoryValue(false);

                    case StoryVarType.String:
                        return new StoryValue(element.ValueKind == JsonValueKind.String ? (element.GetString() ?? string.Empty) : element.GetRawText());
                }
            }

            switch (element.ValueKind)
            {
                case JsonValueKind.Number:
                    return new StoryValue(element.GetDouble());
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return new StoryValue(element.GetBoolean());
                case JsonValueKind.String:
                    return new StoryValue(element.GetString() ?? string.Empty);
                default:
                    return new StoryValue(element.GetRawText());
            }
        }

        private static StoryValue ConvertType(StoryValue sv, StoryVarType targetType, bool strict)
        {
            switch (targetType)
            {
                case StoryVarType.Number:
                    if (sv.Type == StoryVarType.String)
                    {
                        if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                            return new StoryValue(d);
                        if (strict)
                            throw new FormatException($"Cannot convert string '{sv.StringValue}' to number.");
                        return new StoryValue(0.0);
                    }
                    if (sv.Type == StoryVarType.Boolean)
                        return new StoryValue(sv.BoolValue ? 1.0 : 0.0);
                    return sv;

                case StoryVarType.Boolean:
                    if (sv.Type == StoryVarType.String)
                    {
                        if (bool.TryParse(sv.StringValue, out bool b))
                            return new StoryValue(b);
                        if (strict)
                            throw new FormatException($"Cannot convert string '{sv.StringValue}' to boolean.");
                        return new StoryValue(false);
                    }
                    if (sv.Type == StoryVarType.Number)
                        return new StoryValue(Math.Abs(sv.NumberValue) > 1e-9);
                    return sv;

                case StoryVarType.String:
                    return new StoryValue(sv.ToString());

                default:
                    return sv;
            }
        }

        /// <summary>Returns the value as a boxed CLR object suitable for general-purpose use.</summary>
        public object AsObject() => Type switch
        {
            StoryVarType.Number => NumberValue,
            StoryVarType.Boolean => BoolValue,
            StoryVarType.String => StringValue ?? string.Empty,
            _ => string.Empty
        };

        /// <inheritdoc/>
        public override string ToString() => Type switch
        {
            StoryVarType.Number => NumberValue.ToString(CultureInfo.InvariantCulture),
            StoryVarType.Boolean => BoolValue ? "true" : "false",
            StoryVarType.String => StringValue ?? string.Empty,
            _ => string.Empty
        };

        /// <inheritdoc/>
        public bool Equals(StoryValue other)
        {
            if (Type != other.Type) return false;
            return Type switch
            {
                StoryVarType.Number => Math.Abs(NumberValue - other.NumberValue) < 1e-9,
                StoryVarType.Boolean => BoolValue == other.BoolValue,
                StoryVarType.String => string.Equals(StringValue, other.StringValue, StringComparison.Ordinal),
                _ => false
            };
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is StoryValue other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Type, NumberValue, StringValue, BoolValue);

        /// <summary>Equality operator.</summary>
        public static bool operator ==(StoryValue left, StoryValue right) => left.Equals(right);

        /// <summary>Inequality operator.</summary>
        public static bool operator !=(StoryValue left, StoryValue right) => !left.Equals(right);
    }
}
