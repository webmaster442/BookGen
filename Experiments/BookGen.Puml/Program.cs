using System.Buffers.Text;
using System.IO.Compression;

string source = "@startuml\nAlice -> Bob : hello\nFooo -> Bar: baz\n@enduml";

byte[] buffer = new byte[2048];

var withoutBom = new System.Text.UTF8Encoding(false);

byte[] input = withoutBom.GetBytes(source);

if (DeflateEncoder.TryCompress(input, buffer, out int bytesWritten, 9))
{
    string str = convertPuml(buffer, bytesWritten);

    Console.WriteLine(str);
    Console.WriteLine("SoWkIImgAStDuNBCoKnELT2rKt3AJrAmKiX8pSd9vtBBpyy7YoKMMIaa9LPnEQJcfG1L0m00");
}


const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_";

string convertPuml(byte[] bytes, int length)
{
    var input = bytes.AsSpan(0, length);
    var result = new System.Text.StringBuilder();

    for (int i = 0; i < input.Length; i += 3)
    {
        int b1 = input[i];
        int b2 = i + 1 < input.Length ? input[i + 1] : 0;
        int b3 = i + 2 < input.Length ? input[i + 2] : 0;

        result.Append(alphabet[b1 >> 2]);
        result.Append(alphabet[((b1 & 0x03) << 4) | (b2 >> 4)]);
        result.Append(alphabet[((b2 & 0x0F) << 2) | (b3 >> 6)]);
        result.Append(alphabet[b3 & 0x3F]);
    }

    return result.ToString();
}
