using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoetixSDK.Core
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
        /// Attempts to convert an arbitrary CLR object into a <see cref="StoryValue"/>, optionally
        /// coercing it to match a target type.
        /// </summary>
        /// <param name="rawValue">The raw value to convert.</param>
        /// <param name="targetType">When provided, the value is coerced to this type.</param>
        /// <param name="result">The parsed <see cref="StoryValue"/> if successful; otherwise default.</param>
        /// <returns><see langword="true"/> if conversion succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryFromRaw(object? rawValue, StoryVarType? targetType, out StoryValue result)
        {
            if (rawValue is null)
            {
                result = targetType switch
                {
                    StoryVarType.Number => new StoryValue(0.0),
                    StoryVarType.Boolean => new StoryValue(false),
                    _ => new StoryValue(string.Empty)
                };
                return true;
            }

            if (rawValue is StoryValue sv)
            {
                if (targetType.HasValue && sv.Type != targetType.Value)
                {
                    return TryConvertType(sv, targetType.Value, out result);
                }
                result = sv;
                return true;
            }

            if (rawValue is JsonElement jsonElement)
            {
                return TryFromJsonElement(jsonElement, targetType, out result);
            }

            if (targetType.HasValue)
            {
                switch (targetType.Value)
                {
                    case StoryVarType.Number:
                        if (rawValue is double dVal) { result = new StoryValue(dVal); return true; }
                        if (rawValue is float fVal) { result = new StoryValue(fVal); return true; }
                        if (rawValue is int iVal) { result = new StoryValue(iVal); return true; }
                        if (rawValue is long lVal) { result = new StoryValue(lVal); return true; }
                        if (rawValue is short sVal) { result = new StoryValue(sVal); return true; }
                        if (rawValue is byte byVal) { result = new StoryValue(byVal); return true; }
                        if (rawValue is decimal decVal) { result = new StoryValue((double)decVal); return true; }
                        if (double.TryParse(rawValue.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                        {
                            result = new StoryValue(d);
                            return true;
                        }
                        result = default;
                        return false;

                    case StoryVarType.Boolean:
                        if (rawValue is bool bVal) { result = new StoryValue(bVal); return true; }
                        if (bool.TryParse(rawValue.ToString(), out bool b))
                        {
                            result = new StoryValue(b);
                            return true;
                        }
                        result = default;
                        return false;

                    default: // StoryVarType.String
                        result = new StoryValue(rawValue.ToString() ?? string.Empty);
                        return true;
                }
            }

            if (rawValue is double d2) { result = new StoryValue(d2); return true; }
            if (rawValue is float f2) { result = new StoryValue(f2); return true; }
            if (rawValue is int i2) { result = new StoryValue(i2); return true; }
            if (rawValue is long l2) { result = new StoryValue(l2); return true; }
            if (rawValue is short sh2) { result = new StoryValue(sh2); return true; }
            if (rawValue is byte by2) { result = new StoryValue(by2); return true; }
            if (rawValue is decimal dec2) { result = new StoryValue((double)dec2); return true; }
            if (rawValue is bool b2) { result = new StoryValue(b2); return true; }
            if (rawValue is string s2)
            {
                if (double.TryParse(s2, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedD))
                {
                    result = new StoryValue(parsedD);
                    return true;
                }
                if (bool.TryParse(s2, out bool parsedB))
                {
                    result = new StoryValue(parsedB);
                    return true;
                }
                result = new StoryValue(s2);
                return true;
            }

            result = default;
            return false;
        }

        /// <summary>
        /// Converts an arbitrary CLR object into a <see cref="StoryValue"/>, optionally coercing
        /// it to match a target type. Throws <see cref="FormatException"/> on conversion failure.
        /// </summary>
        /// <param name="rawValue">The raw value to convert.</param>
        /// <param name="targetType">When provided, the value is coerced to this type.</param>
        /// <returns>The parsed <see cref="StoryValue"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="rawValue"/> cannot be coerced to <paramref name="targetType"/>.</exception>
        public static StoryValue FromRaw(object? rawValue, StoryVarType? targetType = null)
        {
            if (TryFromRaw(rawValue, targetType, out var result))
            {
                return result;
            }
            throw new FormatException($"Cannot parse value '{rawValue}' to {targetType}.");
        }

        /// <summary>
        /// Attempts to convert a <see cref="JsonElement"/> into a <see cref="StoryValue"/>,
        /// optionally coercing it to match a target type.
        /// </summary>
        /// <param name="element">The JSON element to convert.</param>
        /// <param name="targetType">When provided, the element is coerced to this type.</param>
        /// <param name="result">The parsed <see cref="StoryValue"/> if successful; otherwise default.</param>
        /// <returns><see langword="true"/> if conversion succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryFromJsonElement(JsonElement element, StoryVarType? targetType, out StoryValue result)
        {
            if (element.ValueKind == JsonValueKind.Undefined || element.ValueKind == JsonValueKind.Null)
            {
                result = targetType switch
                {
                    StoryVarType.Number => new StoryValue(0.0),
                    StoryVarType.Boolean => new StoryValue(false),
                    _ => new StoryValue(string.Empty)
                };
                return true;
            }

            if (targetType.HasValue)
            {
                switch (targetType.Value)
                {
                    case StoryVarType.Number:
                        if (element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double num))
                        {
                            result = new StoryValue(num);
                            return true;
                        }
                        if (element.ValueKind == JsonValueKind.String && double.TryParse(element.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedNum))
                        {
                            result = new StoryValue(parsedNum);
                            return true;
                        }
                        result = default;
                        return false;

                    case StoryVarType.Boolean:
                        if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
                        {
                            result = new StoryValue(element.GetBoolean());
                            return true;
                        }
                        if (element.ValueKind == JsonValueKind.String && bool.TryParse(element.GetString(), out bool parsedBool))
                        {
                            result = new StoryValue(parsedBool);
                            return true;
                        }
                        result = default;
                        return false;

                    default: // StoryVarType.String
                        result = new StoryValue(element.ValueKind == JsonValueKind.String ? (element.GetString() ?? string.Empty) : element.GetRawText());
                        return true;
                }
            }

            switch (element.ValueKind)
            {
                case JsonValueKind.Number:
                    result = new StoryValue(element.GetDouble());
                    return true;
                case JsonValueKind.True:
                case JsonValueKind.False:
                    result = new StoryValue(element.GetBoolean());
                    return true;
                case JsonValueKind.String:
                    result = new StoryValue(element.GetString() ?? string.Empty);
                    return true;
                default:
                    result = default;
                    return false;
            }
        }

        /// <summary>
        /// Converts a <see cref="JsonElement"/> into a <see cref="StoryValue"/>,
        /// optionally coercing it to a target type. Throws <see cref="FormatException"/> on failure.
        /// </summary>
        /// <param name="element">The JSON element to convert.</param>
        /// <param name="targetType">When provided, the element is coerced to this type.</param>
        /// <returns>The parsed <see cref="StoryValue"/>.</returns>
        /// <exception cref="FormatException">Thrown when <paramref name="element"/> cannot be converted to <paramref name="targetType"/>.</exception>
        public static StoryValue FromJsonElement(JsonElement element, StoryVarType? targetType = null)
        {
            if (TryFromJsonElement(element, targetType, out var result))
            {
                return result;
            }
            throw new FormatException($"JSON element '{element.GetRawText()}' cannot be converted to {targetType}.");
        }

        /// <summary>Tries to convert this value to the specified target <see cref="StoryVarType"/>.</summary>
        public bool TryConvertType(StoryVarType targetType, out StoryValue result) => TryConvertType(this, targetType, out result);

        /// <summary>Tries to convert a given <see cref="StoryValue"/> to the specified target <see cref="StoryVarType"/>.</summary>
        /// <param name="sv">The source story value.</param>
        /// <param name="targetType">The destination type.</param>
        /// <param name="result">The converted value if successful; otherwise default.</param>
        /// <returns>True if conversion succeeded; otherwise false.</returns>
        public static bool TryConvertType(StoryValue sv, StoryVarType targetType, out StoryValue result)
        {
            switch (targetType)
            {
                case StoryVarType.Number:
                    if (sv.Type == StoryVarType.Number)
                    {
                        result = sv;
                        return true;
                    }
                    if (sv.Type == StoryVarType.String)
                    {
                        if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                        {
                            result = new StoryValue(d);
                            return true;
                        }
                        result = default;
                        return false;
                    }
                    // sv.Type == StoryVarType.Boolean
                    result = new StoryValue(sv.BoolValue ? 1.0 : 0.0);
                    return true;

                case StoryVarType.Boolean:
                    if (sv.Type == StoryVarType.Boolean)
                    {
                        result = sv;
                        return true;
                    }
                    if (sv.Type == StoryVarType.String)
                    {
                        if (bool.TryParse(sv.StringValue, out bool b))
                        {
                            result = new StoryValue(b);
                            return true;
                        }
                        if (string.Equals(sv.StringValue, "1", StringComparison.Ordinal))
                        {
                            result = new StoryValue(true);
                            return true;
                        }
                        if (string.Equals(sv.StringValue, "0", StringComparison.Ordinal))
                        {
                            result = new StoryValue(false);
                            return true;
                        }
                        result = default;
                        return false;
                    }
                    // sv.Type == StoryVarType.Number
                    result = new StoryValue(Math.Abs(sv.NumberValue) > 1e-9);
                    return true;

                case StoryVarType.String:
                    result = new StoryValue(sv.ToString());
                    return true;

                default:
                    result = default;
                    return false;
            }
        }

        /// <summary>Returns the value as a boxed CLR object suitable for general-purpose use.</summary>
        public object AsObject() => Type switch
        {
            StoryVarType.Number => NumberValue,
            StoryVarType.Boolean => BoolValue,
            _ => StringValue ?? string.Empty
        };

        /// <inheritdoc/>
        public override string ToString() => Type switch
        {
            StoryVarType.Number => NumberValue.ToString(CultureInfo.InvariantCulture),
            StoryVarType.Boolean => BoolValue ? "true" : "false",
            _ => StringValue ?? string.Empty
        };

        /// <inheritdoc/>
        public bool Equals(StoryValue other)
        {
            if (Type != other.Type) return false;
            return Type switch
            {
                StoryVarType.Number => NumberValue == other.NumberValue,
                StoryVarType.Boolean => BoolValue == other.BoolValue,
                _ => string.Equals(StringValue, other.StringValue, StringComparison.Ordinal)
            };
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is StoryValue other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return Type switch
            {
                StoryVarType.Number => HashCode.Combine(Type, NumberValue),
                StoryVarType.Boolean => HashCode.Combine(Type, BoolValue),
                _ => HashCode.Combine(Type, StringValue)
            };
        }

        /// <summary>Implicitly converts a <see cref="double"/> to a numeric <see cref="StoryValue"/>.</summary>
        public static implicit operator StoryValue(double value) => new(value);

        /// <summary>Implicitly converts an <see cref="int"/> to a numeric <see cref="StoryValue"/>.</summary>
        public static implicit operator StoryValue(int value) => new(value);

        /// <summary>Implicitly converts a <see cref="bool"/> to a boolean <see cref="StoryValue"/>.</summary>
        public static implicit operator StoryValue(bool value) => new(value);

        /// <summary>Implicitly converts a <see cref="string"/> to a string <see cref="StoryValue"/>.</summary>
        public static implicit operator StoryValue(string? value) => new(value ?? string.Empty);

        /// <summary>Equality operator.</summary>
        public static bool operator ==(StoryValue left, StoryValue right) => left.Equals(right);

        /// <summary>Inequality operator.</summary>
        public static bool operator !=(StoryValue left, StoryValue right) => !left.Equals(right);

        /// <summary>
        /// Converts a <see cref="StoryValue"/> into the specified CLR target type <typeparamref name="T"/>,
        /// handling StoryValue identity, numeric primitives, enums, booleans, and strings safely without throwing.
        /// </summary>
        /// <typeparam name="T">The target type to convert into.</typeparam>
        /// <param name="sv">The source story value.</param>
        /// <param name="defaultValue">Fallback value returned if conversion fails.</param>
        /// <returns>The typed value if conversion succeeds; otherwise <paramref name="defaultValue"/>.</returns>
        public static T ConvertStoryValue<T>(StoryValue sv, T defaultValue = default!)
        {
            try
            {
                Type targetType = typeof(T);

                // 1. Direct StoryValue identity
                if (targetType == typeof(StoryValue))
                {
                    return (T)(object)sv;
                }

                // 2. Handle Nullable<T>
                Type? underlyingType = Nullable.GetUnderlyingType(targetType);
                if (underlyingType != null)
                {
                    targetType = underlyingType;
                }

                // 3. Enum types
                if (targetType.IsEnum)
                {
                    Type enumUnderlying = Enum.GetUnderlyingType(targetType);
                    if (sv.Type == StoryVarType.Number)
                    {
                        try
                        {
                            object convertedVal = Convert.ChangeType(Math.Round(sv.NumberValue), enumUnderlying, CultureInfo.InvariantCulture);
                            return (T)Enum.ToObject(targetType, convertedVal);
                        }
                        catch
                        {
                            return defaultValue;
                        }
                    }
                    if (sv.Type == StoryVarType.String && !string.IsNullOrEmpty(sv.StringValue))
                    {
                        if (Enum.TryParse(targetType, sv.StringValue, true, out object? parsedEnum))
                        {
                            return (T)parsedEnum!;
                        }
                        if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedNum))
                        {
                            try
                            {
                                object convertedVal = Convert.ChangeType(Math.Round(parsedNum), enumUnderlying, CultureInfo.InvariantCulture);
                                return (T)Enum.ToObject(targetType, convertedVal);
                            }
                            catch
                            {
                                return defaultValue;
                            }
                        }
                    }
                    return defaultValue;
                }

                // 4. Primitive Numerics
                if (targetType == typeof(int))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)(int)Math.Round(sv.NumberValue);
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)(sv.BoolValue ? 1 : 0);
                    if (int.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) return (T)(object)i;
                    if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double di)) return (T)(object)(int)Math.Round(di);
                    return defaultValue;
                }
                if (targetType == typeof(uint))
                {
                    if (sv.Type == StoryVarType.Number && sv.NumberValue >= 0) return (T)(object)(uint)Math.Round(sv.NumberValue);
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)(sv.BoolValue ? 1U : 0U);
                    if (uint.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint ui)) return (T)(object)ui;
                    if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double dui) && dui >= 0) return (T)(object)(uint)Math.Round(dui);
                    return defaultValue;
                }
                if (targetType == typeof(float))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)(float)sv.NumberValue;
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)(sv.BoolValue ? 1f : 0f);
                    if (float.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out float f)) return (T)(object)f;
                    return defaultValue;
                }
                if (targetType == typeof(double))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)sv.NumberValue;
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)(sv.BoolValue ? 1.0 : 0.0);
                    if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double d)) return (T)(object)d;
                    return defaultValue;
                }
                if (targetType == typeof(long))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)(long)Math.Round(sv.NumberValue);
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)(sv.BoolValue ? 1L : 0L);
                    if (long.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l)) return (T)(object)l;
                    if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double dl)) return (T)(object)(long)Math.Round(dl);
                    return defaultValue;
                }
                if (targetType == typeof(ulong))
                {
                    if (sv.Type == StoryVarType.Number && sv.NumberValue >= 0) return (T)(object)(ulong)Math.Round(sv.NumberValue);
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)(sv.BoolValue ? 1UL : 0UL);
                    if (ulong.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong ul)) return (T)(object)ul;
                    if (double.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out double dul) && dul >= 0) return (T)(object)(ulong)Math.Round(dul);
                    return defaultValue;
                }
                if (targetType == typeof(short))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)(short)Math.Round(sv.NumberValue);
                    if (short.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out short s)) return (T)(object)s;
                    return defaultValue;
                }
                if (targetType == typeof(ushort))
                {
                    if (sv.Type == StoryVarType.Number && sv.NumberValue >= 0) return (T)(object)(ushort)Math.Round(sv.NumberValue);
                    if (ushort.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort us)) return (T)(object)us;
                    return defaultValue;
                }
                if (targetType == typeof(byte))
                {
                    if (sv.Type == StoryVarType.Number && sv.NumberValue >= 0) return (T)(object)(byte)Math.Round(sv.NumberValue);
                    if (byte.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte b)) return (T)(object)b;
                    return defaultValue;
                }
                if (targetType == typeof(sbyte))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)(sbyte)Math.Round(sv.NumberValue);
                    if (sbyte.TryParse(sv.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out sbyte sb)) return (T)(object)sb;
                    return defaultValue;
                }
                if (targetType == typeof(decimal))
                {
                    if (sv.Type == StoryVarType.Number) return (T)(object)(decimal)sv.NumberValue;
                    if (decimal.TryParse(sv.StringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal dec)) return (T)(object)dec;
                    return defaultValue;
                }

                // 5. Boolean
                if (targetType == typeof(bool))
                {
                    if (sv.Type == StoryVarType.Boolean) return (T)(object)sv.BoolValue;
                    if (sv.Type == StoryVarType.Number) return (T)(object)(Math.Abs(sv.NumberValue) > 1e-9);
                    if (sv.Type == StoryVarType.String)
                    {
                        if (bool.TryParse(sv.StringValue, out bool bVal)) return (T)(object)bVal;
                        if (string.Equals(sv.StringValue, "1", StringComparison.Ordinal)) return (T)(object)true;
                        if (string.Equals(sv.StringValue, "0", StringComparison.Ordinal)) return (T)(object)false;
                    }
                    return defaultValue;
                }

                // 6. String
                if (targetType == typeof(string))
                {
                    return (T)(object)sv.ToString();
                }

                // 7. General CLR ChangeType fallback
                object boxed = sv.AsObject();
                return (T)Convert.ChangeType(boxed, targetType, CultureInfo.InvariantCulture);
            }
            catch
            {
                return defaultValue;
            }
        }

        /// <summary>
        /// Converts this <see cref="StoryValue"/> into the specified CLR target type <typeparamref name="T"/>.
        /// </summary>
        public T ConvertTo<T>(T defaultValue = default!) => ConvertStoryValue<T>(this, defaultValue);

    }
}
