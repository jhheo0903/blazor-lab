using System.Globalization;
using System.Text;

namespace DeployTool.Services;

/// <summary>
/// 외부 프로세스의 표준 출력을 줄 단위로 디코딩합니다.
/// 인코딩을 지정하지 않으면 줄마다 UTF-8로 먼저 해석하고, 올바른 UTF-8이 아니면 OEM 코드 페이지(한국어 Windows는 949)로 해석합니다.
/// 콘솔 프로그램이 UTF-8 / CP949 출력을 섞어 쓰는 경우에도 한글이 깨지지 않게 하기 위함입니다.
/// </summary>
internal static class ProcessOutputDecoder
{
    private const int BufferSize = 4096;
    private const byte LineFeed = (byte)'\n';
    private const byte CarriageReturn = (byte)'\r';

    // 잘못된 바이트를 만나면 예외를 던지는 UTF-8 — 대체 문자(�)로 조용히 깨지는 것을 막는다
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly Encoding OemEncoding;

    static ProcessOutputDecoder()
    {
        // euc-kr(949) 등 코드 페이지 인코딩 사용을 위해 등록
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        OemEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
    }

    /// <summary>
    /// 스트림을 끝까지 읽으며 한 줄씩 콜백합니다. '\n'(0x0A)은 UTF-8·CP949 어느 쪽에서도 다른 문자의 일부가 아니므로 바이트 단위로 안전하게 나눌 수 있습니다.
    /// </summary>
    public static async Task ReadLinesAsync(
        Stream stream,
        Encoding? encoding,
        Action<string> onLine,
        CancellationToken cancellationToken = default)
    {
        var buffer = new byte[BufferSize];
        using var pending = new MemoryStream();

        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            var start = 0;
            for (var i = 0; i < read; i++)
            {
                if (buffer[i] != LineFeed) continue;

                pending.Write(buffer, start, i - start);
                onLine(DecodeLine(pending, encoding));
                pending.SetLength(0);
                start = i + 1;
            }
            pending.Write(buffer, start, read - start);
        }

        if (pending.Length > 0)
            onLine(DecodeLine(pending, encoding));
    }

    /// <summary>
    /// 스트림 전체를 읽어 문자열로 디코딩합니다.
    /// </summary>
    public static async Task<string> ReadToEndAsync(
        Stream stream,
        Encoding? encoding = null,
        CancellationToken cancellationToken = default)
    {
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory, cancellationToken);
        return Decode(memory.GetBuffer().AsSpan(0, (int)memory.Length), encoding);
    }

    private static string DecodeLine(MemoryStream line, Encoding? encoding)
    {
        var bytes = line.GetBuffer().AsSpan(0, (int)line.Length);
        if (bytes.Length > 0 && bytes[^1] == CarriageReturn)
            bytes = bytes[..^1];
        return Decode(bytes, encoding);
    }

    private static string Decode(ReadOnlySpan<byte> bytes, Encoding? encoding)
    {
        if (encoding is not null)
            return encoding.GetString(bytes);

        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return OemEncoding.GetString(bytes);
        }
    }
}
