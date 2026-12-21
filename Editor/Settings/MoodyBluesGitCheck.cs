using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace MoodyBlues.EditorTools
{
    /// <summary>Asks git whether it tracks or ignores the .env file. Reads nothing from the file itself. Slow on a big repository, so it runs off the main thread.</summary>
    public static class MoodyBluesGitCheck
    {
        private const int TimeoutMilliseconds = 5000;

        public static Task<GitIgnoreState> CheckAsync(string envPath) => Task.Run(() => Check(envPath));

        /// <summary>Tracked wins over ignored: git keeps tracking a file that a .gitignore line matches.</summary>
        public static GitIgnoreState Check(string envPath)
        {
            string folder = Path.GetDirectoryName(envPath);
            string name = Path.GetFileName(envPath);

            int tracked = Run(folder, "ls-files", "--error-unmatch", "--", name);
            if (tracked == 0) return GitIgnoreState.Tracked;
            if (tracked == 128) return GitIgnoreState.NotARepository;
            if (tracked != 1) return GitIgnoreState.Unknown;

            int ignored = Run(folder, "check-ignore", "-q", "--", name);
            if (ignored == 0) return GitIgnoreState.Ignored;
            return ignored == 1 ? GitIgnoreState.NotIgnored : GitIgnoreState.Unknown;
        }

        /// <summary>The git exit code, or -1 if git could not be run or took too long.</summary>
        private static int Run(string folder, params string[] arguments)
        {
            try
            {
                var info = new ProcessStartInfo("git")
                {
                    WorkingDirectory = folder,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                foreach (string argument in arguments) info.ArgumentList.Add(argument);

                using (Process process = Process.Start(info))
                {
                    if (process == null) return -1;
                    process.StandardOutput.ReadToEnd();
                    if (!process.WaitForExit(TimeoutMilliseconds))
                    {
                        process.Kill();
                        return -1;
                    }
                    return process.ExitCode;
                }
            }
            catch (Exception)
            {
                return -1;
            }
        }
    }
}
