// Headless check of cEwEDatabase.EnableLocalStaging for a plain console host and a SQLite model.
// Usage: StagingConsole <path to a .sqlite / .ewesqlite model>. Exit code 0 = all checks passed.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using EwECore;
using EwECore.Database;

internal static class Program
{
    private static int s_failures;

    private static int Main(string[] args)
    {
        if (args.Length != 1 || !File.Exists(args[0]))
        {
            Console.Error.WriteLine("Usage: StagingConsole <model.sqlite>");
            return 2;
        }

        // EwECore reports failures through Trace.TraceError: show them on the console.
        Trace.Listeners.Add(new ShortTraceListener());

        // The real file lives in a private temp folder, so the sample model is never touched.
        string dir = Path.Combine(Path.GetTempPath(), "EwE-StagingConsole-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string real = Path.Combine(dir, Path.GetFileName(args[0]));
        File.Copy(args[0], real);
        File.SetAttributes(real, FileAttributes.Normal);

        string stagingDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ecopath with Ecosim", "DBs");
        string pattern = "Temp" + Path.GetFileNameWithoutExtension(real) + ".*" + Path.GetExtension(real);
        Func<string[]> staged = () => Directory.Exists(stagingDir)
            ? Directory.GetFiles(stagingDir, pattern) : new string[0];
        string[] before = staged();
        string newName = "Staging console test " + Guid.NewGuid().ToString("N").Substring(0, 8);

        try
        {
            Check(!cEwEDatabase.EnableLocalStaging, "EnableLocalStaging is False by default");
            cEwEDatabase.EnableLocalStaging = true;

            string hash0 = Hash(real);
            cCore core = new cCore();
            try
            {
                Check(core.LoadModel(real), "LoadModel opens the SQLite model");
                string[] during = staged().Except(before).ToArray();
                Check(during.Length == 1, "exactly one working copy is staged (found " + during.Length + ")");
                Check(Hash(real) == hash0, "opening leaves the real file untouched");

                core.get_EcopathGroupInputs(1).Name = newName;
                Check(core.SaveChanges(true), "SaveChanges commits the edit");
                Check(Hash(real) == hash0, "the edit goes to the working copy, not the real file");
                Check(core.Save(), "Save publishes the working copy");
                Check(Hash(real) != hash0, "Save changed the real file");
            }
            finally { Close(core); }

            Check(staged().Except(before).Count() == 0, "closing removes the working copy");

            // Staging off again: the published edit must be in the real file.
            cEwEDatabase.EnableLocalStaging = false;
            core = new cCore();
            try
            {
                Check(core.LoadModel(real), "the published model re-opens");
                Check(core.get_EcopathGroupInputs(1).Name == newName, "the published model holds the edit");
                Check(staged().Except(before).Count() == 0, "staging off: no working copy is created");
            }
            finally { Close(core); }
        }
        catch (Exception ex)
        {
            Fail("unexpected exception: " + ex);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }

        Console.WriteLine(s_failures == 0 ? "ALL CHECKS PASSED" : s_failures + " CHECK(S) FAILED");
        return s_failures == 0 ? 0 : 1;
    }

    private static void Close(cCore core)
    {
        try { core.CloseModel(); } catch { }
        try { core.Dispose(); } catch { }
    }

    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            return BitConverter.ToString(sha.ComputeHash(fs));
    }

    private static void Check(bool ok, string what)
    {
        if (ok) Console.WriteLine("  PASS  " + what); else Fail(what);
    }

    private static void Fail(string what)
    {
        s_failures++;
        Console.WriteLine("  FAIL  " + what);
    }
}

// Short "[info]/[warn]/[error]" prefix instead of the stock "<process> Information: 0 :".
internal sealed class ShortTraceListener : TraceListener
{
    private static string Tag(TraceEventType t)
    {
        switch (t)
        {
            case TraceEventType.Critical:
            case TraceEventType.Error: return "[error] ";
            case TraceEventType.Warning: return "[warn] ";
            default: return "[info] ";
        }
    }

    public override void TraceEvent(TraceEventCache c, string source, TraceEventType type, int id, string message)
    {
        Console.WriteLine(Tag(type) + message);
    }

    public override void TraceEvent(TraceEventCache c, string source, TraceEventType type, int id,
        string format, params object[] args)
    {
        Console.WriteLine(Tag(type) + (args == null || args.Length == 0 ? format : string.Format(format, args)));
    }

    public override void Write(string message) { Console.Write(message); }

    public override void WriteLine(string message) { Console.WriteLine(message); }
}
