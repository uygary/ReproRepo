using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace VulkanResizeComparison;

internal static class Program
{
    private static int Main(string[] args)
    {
        string label = "Unknown";
        bool autoTest = false;
        string phaseArg = null;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--label" && i + 1 < args.Length)
            {
                label = args[i + 1];
                i++;
            }
            else if (args[i] == "--auto-test")
            {
                autoTest = true;
            }
            else if (args[i] == "--phase" && i + 1 < args.Length)
            {
                phaseArg = args[i + 1];
                i++;
            }
        }

        if (!autoTest)
        {
            using ReproGame game = new ReproGame(label, false, TestPhase.None);
            game.Run();
            return 0;
        }

        if (!string.IsNullOrEmpty(phaseArg))
        {
            if (!Enum.TryParse<TestPhase>(phaseArg, ignoreCase: true, out TestPhase phase) || phase == TestPhase.None)
            {
                Console.Error.WriteLine($"[{label}] Unknown --phase '{phaseArg}'.");
                return 2;
            }

            using ReproGame game = new ReproGame(label, true, phase);
            game.Run();
            return game.ExitCode;
        }

        string videoDriver = Environment.GetEnvironmentVariable("SDL_VIDEODRIVER") ?? "(default)";
        Console.WriteLine($"=================================================================");
        Console.WriteLine($"[{label}] Starting --auto-test (SDL_VIDEODRIVER={videoDriver})");
        Console.WriteLine($"=================================================================");
        Console.Out.Flush();

        List<TestPhase> phases = new List<TestPhase>
        {
            TestPhase.Startup,
            TestPhase.ApplyChanges
        };

        if (string.Equals(videoDriver, "x11", StringComparison.OrdinalIgnoreCase))
        {
            phases.Add(TestPhase.ResizeStorm);
        }
        else
        {
            Console.WriteLine($"[{label}] [SKIP] Phase 3 (ResizeStorm): requires SDL_VIDEODRIVER=x11 (current={videoDriver}); Wayland clients cannot externally resize surfaces without compositor input injection.");
        }

        int overallExitCode = 0;
        string exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath))
        {
            Console.Error.WriteLine($"[{label}] Cannot resolve Environment.ProcessPath for sub-phase launch.");
            return 2;
        }

        string entryDll = typeof(Program).Assembly.Location;
        bool isDotnetHost = string.Equals(System.IO.Path.GetFileNameWithoutExtension(exePath), "dotnet", StringComparison.OrdinalIgnoreCase);

        foreach (TestPhase phase in phases)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false
            };

            if (isDotnetHost)
            {
                psi.ArgumentList.Add(entryDll);
            }

            psi.ArgumentList.Add("--label");
            psi.ArgumentList.Add(label);
            psi.ArgumentList.Add("--auto-test");
            psi.ArgumentList.Add("--phase");
            psi.ArgumentList.Add(phase.ToString());

            using Process proc = Process.Start(psi);
            if (proc == null)
            {
                Console.Error.WriteLine($"[{label}] Failed to launch phase {phase}.");
                overallExitCode = 1;
                continue;
            }

            if (!proc.WaitForExit(15000))
            {
                try
                {
                    proc.Kill(entireProcessTree: true);
                }
                catch
                {
                }

                Console.WriteLine($"[{label}] [FAIL] Phase {phase} timed out after 15s (killed).");
                overallExitCode = 1;
                continue;
            }

            if (proc.ExitCode != 0)
            {
                Console.WriteLine($"[{label}] [FAIL] Phase {phase} exited with code {proc.ExitCode} (0x{proc.ExitCode:X8}).");
                overallExitCode = 1;
            }
        }

        Console.WriteLine($"[{label}] Overall Result: {(overallExitCode == 0 ? "PASS" : "FAIL")}");
        return overallExitCode;
    }
}
