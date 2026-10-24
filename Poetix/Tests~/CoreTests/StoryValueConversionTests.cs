using System;
using System.Text.Json;

using PoetixSDK.Core;

using Xunit;

namespace PoetixSDK.Tests
{
    public class StoryValueConversionTests
    {
        [Fact]
        public void TryConvertType_SameType_ReturnsSelf()
        {
            var num = StoryValue.FromNumber(42.0);
            Assert.True(num.TryConvertType(StoryVarType.Number, out var converted));
            Assert.Equal(42.0, converted.NumberValue);
        }

        [Fact]
        public void TryConvertType_NumberToString_Succeeds()
        {
            var num = StoryValue.FromNumber(123.45);
            Assert.True(num.TryConvertType(StoryVarType.String, out var converted));
            Assert.Equal(StoryVarType.String, converted.Type);
            Assert.Equal("123.45", converted.StringValue);
        }

        [Theory]
        [InlineData(1.0, true)]
        [InlineData(0.0, false)]
        [InlineData(-5.5, true)]
        public void TryConvertType_NumberToBoolean_Succeeds(double input, bool expected)
        {
            var num = StoryValue.FromNumber(input);
            Assert.True(num.TryConvertType(StoryVarType.Boolean, out var converted));
            Assert.Equal(StoryVarType.Boolean, converted.Type);
            Assert.Equal(expected, converted.BoolValue);
        }

        [Theory]
        [InlineData(true, "true")]
        [InlineData(false, "false")]
        public void TryConvertType_BooleanToString_Succeeds(bool input, string expected)
        {
            var b = StoryValue.FromBool(input);
            Assert.True(b.TryConvertType(StoryVarType.String, out var converted));
            Assert.Equal(expected, converted.StringValue);
        }

        [Theory]
        [InlineData(true, 1.0)]
        [InlineData(false, 0.0)]
        public void TryConvertType_BooleanToNumber_Succeeds(bool input, double expected)
        {
            var b = StoryValue.FromBool(input);
            Assert.True(b.TryConvertType(StoryVarType.Number, out var converted));
            Assert.Equal(expected, converted.NumberValue);
        }

        [Theory]
        [InlineData("100", 100.0)]
        [InlineData("-25.5", -25.5)]
        [InlineData("  42  ", 42.0)]
        public void TryConvertType_StringToNumber_Valid_Succeeds(string input, double expected)
        {
            var s = StoryValue.FromString(input);
            Assert.True(s.TryConvertType(StoryVarType.Number, out var converted));
            Assert.Equal(expected, converted.NumberValue);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("")]
        [InlineData("   ")]
        public void TryConvertType_StringToNumber_Invalid_ReturnsFalse(string input)
        {
            var s = StoryValue.FromString(input);
            Assert.False(s.TryConvertType(StoryVarType.Number, out var converted));
            Assert.Equal(default, converted);
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("True", true)]
        [InlineData("TRUE", true)]
        [InlineData("1", true)]
        [InlineData("false", false)]
        [InlineData("False", false)]
        [InlineData("0", false)]
        public void TryConvertType_StringToBoolean_Valid_Succeeds(string input, bool expected)
        {
            var s = StoryValue.FromString(input);
            Assert.True(s.TryConvertType(StoryVarType.Boolean, out var converted));
            Assert.Equal(expected, converted.BoolValue);
        }

        [Fact]
        public void TryConvertType_StringToBoolean_Invalid_ReturnsFalse()
        {
            var s = StoryValue.FromString("not_a_bool");
            Assert.False(s.TryConvertType(StoryVarType.Boolean, out _));
        }

        [Fact]
        public void TryConvertType_InvalidTargetType_ReturnsFalse()
        {
            var s = StoryValue.FromString("test");
            Assert.False(s.TryConvertType((StoryVarType)999, out _));
        }

        [Fact]
        public void TryFromRaw_VariousNumericTypes_Succeeds()
        {
            Assert.True(StoryValue.TryFromRaw((int)10, null, out var valInt));
            Assert.Equal(10.0, valInt.NumberValue);

            Assert.True(StoryValue.TryFromRaw((float)12.5f, null, out var valFloat));
            Assert.Equal(12.5, valFloat.NumberValue);

            Assert.True(StoryValue.TryFromRaw((long)5000L, null, out var valLong));
            Assert.Equal(5000.0, valLong.NumberValue);

            Assert.True(StoryValue.TryFromRaw((short)3, null, out var valShort));
            Assert.Equal(3.0, valShort.NumberValue);

            Assert.True(StoryValue.TryFromRaw((byte)255, null, out var valByte));
            Assert.Equal(255.0, valByte.NumberValue);

            Assert.True(StoryValue.TryFromRaw((decimal)99.99m, null, out var valDecimal));
            Assert.Equal(99.99, Math.Round(valDecimal.NumberValue, 2));
        }

        [Fact]
        public void TryFromRaw_StringWithTargetTypeCoercion()
        {
            Assert.True(StoryValue.TryFromRaw("50", StoryVarType.Number, out var numVal));
            Assert.Equal(50.0, numVal.NumberValue);

            Assert.True(StoryValue.TryFromRaw("true", StoryVarType.Boolean, out var boolVal));
            Assert.True(boolVal.BoolValue);

            Assert.True(StoryValue.TryFromRaw(100, StoryVarType.String, out var strVal));
            Assert.Equal("100", strVal.StringValue);
        }

        [Fact]
        public void TryFromRaw_UnsupportedType_ReturnsFalse()
        {
            Assert.False(StoryValue.TryFromRaw(DateTime.Now, null, out _));
            Assert.False(StoryValue.TryFromRaw(new object(), null, out _));
        }

        [Fact]
        public void TryFromJsonElement_AllValueKinds()
        {
            using var doc = JsonDocument.Parse("{\"n\": 42, \"f\": 3.14, \"t\": true, \"b\": false, \"s\": \"hello\", \"arr\": [1]}");
            var root = doc.RootElement;

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("n"), null, out var valN));
            Assert.Equal(42.0, valN.NumberValue);

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("f"), null, out var valF));
            Assert.Equal(3.14, valF.NumberValue);

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("t"), null, out var valT));
            Assert.True(valT.BoolValue);

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("b"), null, out var valB));
            Assert.False(valB.BoolValue);

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("s"), null, out var valS));
            Assert.Equal("hello", valS.StringValue);

            // Array is unsupported
            Assert.False(StoryValue.TryFromJsonElement(root.GetProperty("arr"), null, out _));
        }

        [Fact]
        public void AsObject_ReturnsExpectedClrBoxedValue()
        {
            var num = StoryValue.FromNumber(42.0);
            Assert.Equal(42.0, num.AsObject());

            var b = StoryValue.FromBool(true);
            Assert.Equal(true, b.AsObject());

            var s = StoryValue.FromString("test");
            Assert.Equal("test", s.AsObject());
        }

        [Fact]
        public void EqualityAndHashcode_BehaveCorrectly()
        {
            var a1 = StoryValue.FromNumber(10.0);
            var a2 = StoryValue.FromNumber(10.0);
            var b = StoryValue.FromNumber(20.0);
            var str = StoryValue.FromString("10.0");

            Assert.True(a1 == a2);
            Assert.False(a1 != a2);
            Assert.True(a1.Equals((object)a2));
            Assert.False(a1.Equals(b));
            Assert.False(a1.Equals(str));
            Assert.False(a1.Equals(null));
            Assert.False(a1.Equals("not_a_story_value"));
            Assert.Equal(a1.GetHashCode(), a2.GetHashCode());
        }

        [Fact]
        public void ToString_FormatsExpectedly()
        {
            Assert.Equal("123.45", StoryValue.FromNumber(123.45).ToString());
            Assert.Equal("true", StoryValue.FromBool(true).ToString());
            Assert.Equal("false", StoryValue.FromBool(false).ToString());
            Assert.Equal("Hello", StoryValue.FromString("Hello").ToString());
        }

        [Fact]
        public void TryFromRaw_NullValue_WithVariousTargetTypes()
        {
            Assert.True(StoryValue.TryFromRaw(null, StoryVarType.Number, out var vNum));
            Assert.Equal(StoryVarType.Number, vNum.Type);
            Assert.Equal(0.0, vNum.NumberValue);

            Assert.True(StoryValue.TryFromRaw(null, StoryVarType.Boolean, out var vBool));
            Assert.Equal(StoryVarType.Boolean, vBool.Type);
            Assert.False(vBool.BoolValue);

            Assert.True(StoryValue.TryFromRaw(null, StoryVarType.String, out var vStr));
            Assert.Equal(StoryVarType.String, vStr.Type);
            Assert.Equal(string.Empty, vStr.StringValue);

            Assert.True(StoryValue.TryFromRaw(null, null, out var vNullTarget));
            Assert.Equal(StoryVarType.String, vNullTarget.Type);
            Assert.Equal(string.Empty, vNullTarget.StringValue);
        }

        [Fact]
        public void TryFromRaw_StoryValueInput_PreservesOrConverts()
        {
            var orig = StoryValue.FromNumber(42.0);

            Assert.True(StoryValue.TryFromRaw(orig, StoryVarType.Number, out var vSame));
            Assert.Equal(42.0, vSame.NumberValue);

            Assert.True(StoryValue.TryFromRaw(orig, StoryVarType.String, out var vCoerced));
            Assert.Equal("42", vCoerced.StringValue);

            Assert.True(StoryValue.TryFromRaw(orig, null, out var vNoTarget));
            Assert.Equal(42.0, vNoTarget.NumberValue);
        }

        [Fact]
        public void TryFromRaw_JsonElementInput_DelegatesCorrectly()
        {
            using var doc = JsonDocument.Parse("123");
            Assert.True(StoryValue.TryFromRaw(doc.RootElement, StoryVarType.Number, out var vNum));
            Assert.Equal(123.0, vNum.NumberValue);
        }

        [Fact]
        public void TryFromRaw_StringInference_WithoutTargetType()
        {
            Assert.True(StoryValue.TryFromRaw("45.67", null, out var vNum));
            Assert.Equal(StoryVarType.Number, vNum.Type);
            Assert.Equal(45.67, vNum.NumberValue);

            Assert.True(StoryValue.TryFromRaw("true", null, out var vBool));
            Assert.Equal(StoryVarType.Boolean, vBool.Type);
            Assert.True(vBool.BoolValue);

            Assert.True(StoryValue.TryFromRaw("Hello World", null, out var vStr));
            Assert.Equal(StoryVarType.String, vStr.Type);
            Assert.Equal("Hello World", vStr.StringValue);
        }

        [Fact]
        public void TryFromRaw_ArbitraryObject_FailsCoercion()
        {
            Assert.False(StoryValue.TryFromRaw(new object(), StoryVarType.Number, out _));
            Assert.False(StoryValue.TryFromRaw(new object(), StoryVarType.Boolean, out _));
        }

        [Fact]
        public void TryFromJsonElement_StringCoercionToNumberAndBool()
        {
            using var doc = JsonDocument.Parse("{\"numStr\": \"42.5\", \"badNum\": \"xyz\", \"boolStr\": \"true\", \"badBool\": \"xyz\", \"text\": \"hello\"}");
            var root = doc.RootElement;

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("numStr"), StoryVarType.Number, out var vNum));
            Assert.Equal(42.5, vNum.NumberValue);

            Assert.False(StoryValue.TryFromJsonElement(root.GetProperty("badNum"), StoryVarType.Number, out _));

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("boolStr"), StoryVarType.Boolean, out var vBool));
            Assert.True(vBool.BoolValue);

            Assert.False(StoryValue.TryFromJsonElement(root.GetProperty("badBool"), StoryVarType.Boolean, out _));

            Assert.True(StoryValue.TryFromJsonElement(root.GetProperty("text"), StoryVarType.String, out var vStr));
            Assert.Equal("hello", vStr.StringValue);
        }

        [Fact]
        public void FromJsonElement_Valid_ReturnsStoryValue()
        {
            using var doc = JsonDocument.Parse("100");
            var val = StoryValue.FromJsonElement(doc.RootElement, StoryVarType.Number);
            Assert.Equal(100.0, val.NumberValue);
        }

        [Fact]
        public void FromJsonElement_Invalid_ThrowsFormatException()
        {
            using var doc = JsonDocument.Parse("{\"key\": \"val\"}");
            Assert.Throws<FormatException>(() => StoryValue.FromJsonElement(doc.RootElement, StoryVarType.Number));
        }

        [Fact]
        public void TryConvertType_BooleanToBoolean_ReturnsSelf()
        {
            var b = StoryValue.FromBool(true);
            Assert.True(b.TryConvertType(StoryVarType.Boolean, out var bSame));
            Assert.True(bSame.BoolValue);
        }

        [Fact]
        public void Equality_BooleanAndStringValues()
        {
            var b1 = StoryValue.FromBool(true);
            var b2 = StoryValue.FromBool(true);
            var b3 = StoryValue.FromBool(false);
            Assert.True(b1.Equals(b2));
            Assert.False(b1.Equals(b3));

            var s1 = StoryValue.FromString("abc");
            var s2 = StoryValue.FromString("abc");
            var s3 = StoryValue.FromString("xyz");
            Assert.True(s1.Equals(s2));
            Assert.False(s1.Equals(s3));
        }

        [Fact]
        public void DefaultStoryValue_HandledGracefully()
        {
            var def = default(StoryValue);

            Assert.Equal(StoryVarType.Number, def.Type);
            Assert.Equal(0.0, (double)def.AsObject());
            Assert.Equal("0", def.ToString());
            Assert.False(def.TryConvertType((StoryVarType)999, out _));
        }
    }

    public enum TestQuestStatus
    {
        NotStarted = 0,
        InProgress = 1,
        Completed = 2
    }

    public enum LargeLongEnum : long
    {
        Zero = 0L,
        Large = 5_000_000_000L
    }

    public enum ByteEnum : byte
    {
        Min = 0,
        Mid = 128,
        Max = 255
    }

    public class StoryValueRunnerConversionTests
    {
        [Fact]
        public void ConvertStoryValue_Identity_ReturnsSameStoryValue()
        {
            var sv = StoryValue.FromNumber(123.45);
            var result = StoryValue.ConvertStoryValue<StoryValue>(sv);
            Assert.Equal(sv, result);
        }

        [Fact]
        public void ConvertStoryValue_Float_ConvertsProperly()
        {
            var num = StoryValue.FromNumber(45.75);
            Assert.Equal(45.75f, StoryValue.ConvertStoryValue<float>(num));

            var str = StoryValue.FromString("12.5");
            Assert.Equal(12.5f, StoryValue.ConvertStoryValue<float>(str));

            var b = StoryValue.FromBool(true);
            Assert.Equal(1.0f, StoryValue.ConvertStoryValue<float>(b));

            var invalid = StoryValue.FromString("not_a_float");
            Assert.Equal(9.99f, StoryValue.ConvertStoryValue<float>(invalid, 9.99f));
        }

        [Fact]
        public void ConvertStoryValue_Enum_FromNumericAndString()
        {
            var num = StoryValue.FromNumber(1.0);
            Assert.Equal(TestQuestStatus.InProgress, StoryValue.ConvertStoryValue<TestQuestStatus>(num));

            var str = StoryValue.FromString("Completed");
            Assert.Equal(TestQuestStatus.Completed, StoryValue.ConvertStoryValue<TestQuestStatus>(str));

            var strCase = StoryValue.FromString("inprogress");
            Assert.Equal(TestQuestStatus.InProgress, StoryValue.ConvertStoryValue<TestQuestStatus>(strCase));

            var invalid = StoryValue.FromString("NonExistentStatus");
            Assert.Equal(TestQuestStatus.NotStarted, StoryValue.ConvertStoryValue<TestQuestStatus>(invalid, TestQuestStatus.NotStarted));
        }

        [Fact]
        public void ConvertStoryValue_LongEnum_LargeValue_Succeeds()
        {
            var num = StoryValue.FromNumber(5_000_000_000.0);
            Assert.Equal(LargeLongEnum.Large, StoryValue.ConvertStoryValue<LargeLongEnum>(num));

            var strNum = StoryValue.FromString("5000000000");
            Assert.Equal(LargeLongEnum.Large, StoryValue.ConvertStoryValue<LargeLongEnum>(strNum));

            var strName = StoryValue.FromString("Large");
            Assert.Equal(LargeLongEnum.Large, StoryValue.ConvertStoryValue<LargeLongEnum>(strName));

            var invalid = StoryValue.FromString("999999999999999999999999999999");
            Assert.Equal(LargeLongEnum.Zero, StoryValue.ConvertStoryValue<LargeLongEnum>(invalid, LargeLongEnum.Zero));
        }

        [Fact]
        public void ConvertStoryValue_ByteEnum_Succeeds()
        {
            var num = StoryValue.FromNumber(128.0);
            Assert.Equal(ByteEnum.Mid, StoryValue.ConvertStoryValue<ByteEnum>(num));

            var strNum = StoryValue.FromString("255");
            Assert.Equal(ByteEnum.Max, StoryValue.ConvertStoryValue<ByteEnum>(strNum));

            var strName = StoryValue.FromString("Mid");
            Assert.Equal(ByteEnum.Mid, StoryValue.ConvertStoryValue<ByteEnum>(strName));

            var overflow = StoryValue.FromNumber(300.0);
            Assert.Equal(ByteEnum.Min, StoryValue.ConvertStoryValue<ByteEnum>(overflow, ByteEnum.Min));
        }

        [Fact]
        public void ConvertStoryValue_NullableEnum_Succeeds()
        {
            var num = StoryValue.FromNumber(1.0);
            Assert.Equal(TestQuestStatus.InProgress, StoryValue.ConvertStoryValue<TestQuestStatus?>(num));

            var str = StoryValue.FromString("Completed");
            Assert.Equal(TestQuestStatus.Completed, StoryValue.ConvertStoryValue<TestQuestStatus?>(str));

            var invalid = StoryValue.FromString("InvalidEnumName");
            Assert.Null(StoryValue.ConvertStoryValue<TestQuestStatus?>(invalid, null));
        }

        [Fact]
        public void ConvertStoryValue_UnsignedTypes_Succeeds()
        {
            // uint
            Assert.Equal(42U, StoryValue.ConvertStoryValue<uint>(StoryValue.FromNumber(42.0)));
            Assert.Equal(1U, StoryValue.ConvertStoryValue<uint>(StoryValue.FromBool(true)));
            Assert.Equal(100U, StoryValue.ConvertStoryValue<uint>(StoryValue.FromString("100")));
            Assert.Equal(0U, StoryValue.ConvertStoryValue<uint>(StoryValue.FromNumber(-5.0)));

            // ulong
            Assert.Equal(10_000_000_000UL, StoryValue.ConvertStoryValue<ulong>(StoryValue.FromNumber(10_000_000_000.0)));
            Assert.Equal(1UL, StoryValue.ConvertStoryValue<ulong>(StoryValue.FromBool(true)));
            Assert.Equal(5_000_000_000UL, StoryValue.ConvertStoryValue<ulong>(StoryValue.FromString("5000000000")));
            Assert.Equal(0UL, StoryValue.ConvertStoryValue<ulong>(StoryValue.FromNumber(-10.0)));

            // ushort
            Assert.Equal((ushort)500, StoryValue.ConvertStoryValue<ushort>(StoryValue.FromNumber(500.0)));
            Assert.Equal((ushort)1234, StoryValue.ConvertStoryValue<ushort>(StoryValue.FromString("1234")));
            Assert.Equal((ushort)0, StoryValue.ConvertStoryValue<ushort>(StoryValue.FromNumber(-1.0)));

            // sbyte
            Assert.Equal((sbyte)-42, StoryValue.ConvertStoryValue<sbyte>(StoryValue.FromNumber(-42.0)));
            Assert.Equal((sbyte)100, StoryValue.ConvertStoryValue<sbyte>(StoryValue.FromString("100")));

            // byte
            Assert.Equal((byte)200, StoryValue.ConvertStoryValue<byte>(StoryValue.FromNumber(200.0)));
            Assert.Equal((byte)0, StoryValue.ConvertStoryValue<byte>(StoryValue.FromNumber(-10.0)));
        }
    }
}
