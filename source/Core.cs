// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public static class Compressor
{
    public static readonly int[] Dpi = { 300, 200, 150, 100, 72 };
    public static readonly int[] Quality = { 90, 85, 75, 60, 45 };
    public static readonly int[] MonoDpi = { 600, 400, 300, 200, 150 };
    // pdfwrite uses Distiller dictionaries; JPEGQ only controls JPEG raster devices.
    static readonly string[] QFactor = { "0.2", "0.3", "0.5", "0.8", "1.111111" };

    // Returns null when rewriting offers no size benefit. Never overwrites a file.
    public static string Compress(string input, int level, CancellationToken cancel, string engine)
    {
        if (level < 0 || level >= Dpi.Length) throw new ArgumentOutOfRangeException("level", "压缩强度无效。");
        input = Path.GetFullPath(input);
        if (!String.Equals(Path.GetExtension(input), ".pdf", StringComparison.OrdinalIgnoreCase))
            throw new IOException("请选择 PDF 文件。");
        if (!File.Exists(engine)) throw new IOException("缺少压缩引擎，请完整解压程序包后运行。");
        cancel.ThrowIfCancellationRequested();
        string dir = Path.GetDirectoryName(input);
        string tempName = ".pdfcompress-" + Guid.NewGuid().ToString("N") + ".pdf";
        string temp = Path.Combine(dir, tempName);
        try
        {
            // Keep input open without write/delete sharing throughout the operation.
            using (var source = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] header = new byte[1024];
                int count = source.Read(header, 0, header.Length);
                if (!Encoding.ASCII.GetString(header, 0, count).Contains("%PDF-"))
                    throw new IOException("文件不是有效的 PDF。");
                source.Position = 0;
                var info = new ProcessStartInfo(Path.GetFullPath(engine));
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WorkingDirectory = dir;
                info.RedirectStandardInput = true;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                info.EnvironmentVariables.Remove("GS_OPTIONS");
                info.EnvironmentVariables.Remove("GS_LIB");
                // Relative ASCII output plus stdin avoids filename encoding and option injection.
                info.Arguments = "-dSAFER -dBATCH -dNOPAUSE -dQUIET -dPDFSTOPONERROR -sDEVICE=pdfwrite " +
                    "-dCompatibilityLevel=1.7 -dAutoRotatePages=/None -dDetectDuplicateImages=true " +
                    "-dCompressFonts=true -dSubsetFonts=true -dPassThroughJPEGImages=false -dPassThroughJPXImages=false " +
                    "-dDownsampleColorImages=true -dDownsampleGrayImages=true -dDownsampleMonoImages=true " +
                    "-dColorImageDownsampleType=/Bicubic -dGrayImageDownsampleType=/Bicubic " +
                    "-dColorImageDownsampleThreshold=1.0 -dGrayImageDownsampleThreshold=1.0 -dMonoImageDownsampleThreshold=1.0 " +
                    "-dAutoFilterColorImages=false -dAutoFilterGrayImages=false " +
                    "-dColorImageFilter=/DCTEncode -dGrayImageFilter=/DCTEncode " +
                    "-dColorImageResolution=" + Dpi[level] + " -dGrayImageResolution=" + Dpi[level] +
                    " -dMonoImageResolution=" + MonoDpi[level] +
                    " -sOutputFile=" + tempName + " -c \"<< /ColorImageDict << /QFactor " + QFactor[level] +
                    " /HSamples [1 1 1 1] /VSamples [1 1 1 1] >> /GrayImageDict << /QFactor " +
                    QFactor[level] + " >> >> setdistillerparams\" -f -";
                using (var process = new Process { StartInfo = info })
                {
                    process.Start();
                    using (cancel.Register(delegate {
                        try { if (!process.HasExited) process.Kill(); }
                        catch (InvalidOperationException) { }
                        catch (System.ComponentModel.Win32Exception) { }
                    }))
                    {
                        // Drain both pipes concurrently without retaining unbounded engine logs.
                        Task stdout = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
                        Task stderr = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
                        IOException writeError = null;
                        try { source.CopyTo(process.StandardInput.BaseStream); }
                        catch (IOException e) { writeError = e; }
                        finally { try { process.StandardInput.Close(); } catch (IOException) { } }
                        process.WaitForExit();
                        Task.WaitAll(stdout, stderr);
                        cancel.ThrowIfCancellationRequested();
                        if (process.ExitCode != 0 || writeError != null)
                            throw new IOException("压缩失败：文件可能已损坏、被加密或包含不支持的内容。");
                    }
                }
                cancel.ThrowIfCancellationRequested();
                // A clean engine exit plus a complete PDF envelope is required before publication.
                using (var output = File.OpenRead(temp))
                {
                    byte[] start = new byte[5];
                    if (output.Read(start, 0, 5) != 5 || Encoding.ASCII.GetString(start) != "%PDF-")
                        throw new IOException("压缩引擎没有生成有效的 PDF。");
                    output.Position = Math.Max(0, output.Length - 1024);
                    byte[] tail = new byte[1024];
                    int n = output.Read(tail, 0, tail.Length);
                    if (!Encoding.ASCII.GetString(tail, 0, n).Contains("%%EOF"))
                        throw new IOException("压缩结果不完整，未保存。");
                    if (output.Length >= source.Length) return null;
                }
                string stem = Path.Combine(dir, Path.GetFileNameWithoutExtension(input) + "_压缩");
                for (int suffix = 1; ; suffix++)
                {
                    cancel.ThrowIfCancellationRequested();
                    string destination = stem + (suffix == 1 ? "" : " (" + suffix + ")") + ".pdf";
                    try { File.Move(temp, destination); return destination; }
                    catch (IOException) { if (!File.Exists(destination)) throw; }
                }
            }
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
