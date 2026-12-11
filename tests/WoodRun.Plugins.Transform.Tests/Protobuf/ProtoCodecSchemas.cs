namespace WoodRun.Plugins.Transform.Tests.Protobuf;

internal static class ProtoCodecSchemas
{
    public const string Proto3 = """
        syntax = "proto3";
        package codec;
        import "google/protobuf/timestamp.proto";
        enum Color { RED = 0; GREEN = 1; BLUE = 2; }
        message Scalars {
          int32 i32 = 1; int64 i64 = 2; uint32 u32 = 3; uint64 u64 = 4; sint32 s32 = 5; sint64 s64 = 6;
          fixed32 f32 = 7; fixed64 f64 = 8; sfixed32 sf32 = 9; sfixed64 sf64 = 10; float fl = 11; double db = 12;
          bool flag = 13; string text = 14; bytes data = 15; Color color = 16;
        }
        message Containers {
          repeated int32 numbers = 1;
          repeated string names = 2;
          map<string, int32> counts = 3;
          map<int32, string> labels = 4;
          repeated Scalars items = 5;
          Scalars single = 6;
          oneof choice { string word = 7; int32 digit = 8; }
          google.protobuf.Timestamp at = 9;
          optional int32 maybe = 10;
        }
        """;

    public const string Proto2 = """
        syntax = "proto2";
        package legacy;
        message Old {
          optional int32 a = 1 [default = 5];
          repeated int32 list = 2 [packed = true];
          optional string s = 3;
        }
        """;
}
