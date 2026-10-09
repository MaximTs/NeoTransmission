using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Reflection;

namespace NeoTransmission.GetVersion
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                if (args.Length != 1)
                    throw new ArgumentException("Specify one application EXE or assembly DLL.");
                Version ver = Version.Parse(System.Diagnostics.FileVersionInfo.GetVersionInfo(Path.GetFullPath(args[0])).FileVersion);
                Console.WriteLine(string.Format("{0}.{1}", ver.Major, ver.Minor));
                Environment.ExitCode = 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e.Source + ": " + e.Message);
                Environment.ExitCode = 1;
            }
        }
    }
}
