using System;
using System.Diagnostics;

namespace Aurora.Misc.Process
{
    public enum LaunchStatus
    {
        ERROR = 0,
        SUCCESS = 1,
        TIMEOUT = 2
    }

    public class Launch
    {
        public static Exception LastError;

        /// <summary>
        /// Open a file, directory or address with the application the system has assigned to it, without waiting for it
        /// </summary>
        /// <param name="path">file, directory or address to open</param>
        /// <param name="workingDirectory">directory the application is started in, optional</param>
        public static void Open(string path, string? workingDirectory = null)
        {
            ProcessStartInfo start = new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = workingDirectory ?? string.Empty };
            using (System.Diagnostics.Process.Start(start)) { }
        }

        /// <summary>
        ///     Launch a command with the given parameters and wait for its execution to complete
        /// </summary>
        /// <param name="command">Commandstring for the launch</param>
        /// <param name="parameter">parameter for the execution</param>
        /// <param name="retVal">Returncode from the completed command</param>
        /// <returns>Information about the launched command</returns>
        public static LaunchStatus Execute(string command, string parameter, out int retVal)
        {
            return (Execute(command, parameter, 0, out retVal));
        }

        /// <summary>
        ///     Launch a command with the given parameter
        /// </summary>
        /// <param name="command">Commandstring for the launch</param>
        /// <param name="parameter">configData to be passed to the launched command</param>
        /// <param name="timeout">milliseconds to wait for the end of the command, 0 waits without limit. The command is not ended after this time</param>
        /// <param name="retVal">Returncode from the completed command, 0 after a timeout</param>
        /// <returns>Information about the launched command</returns>
        public static LaunchStatus Execute(string command, string parameter, int timeout, out int retVal)
        {
            bool completed = true;
            LaunchStatus reply = LaunchStatus.SUCCESS;

            retVal = 0;
            try
            {
                System.Diagnostics.Process kopierer = new System.Diagnostics.Process();
                command = Environment.ExpandEnvironmentVariables(command);
                parameter = Environment.ExpandEnvironmentVariables(parameter);
                kopierer.StartInfo = new ProcessStartInfo(command);
                kopierer.StartInfo.Arguments = parameter;

                kopierer.Start();

                if (timeout > 0)
                    completed = kopierer.WaitForExit(timeout);
                else
                    kopierer.WaitForExit();

                // the program keeps running, there is no exit code yet
                if (!completed && !kopierer.HasExited)
                    return (LaunchStatus.TIMEOUT);

                retVal = kopierer.ExitCode;
                if (retVal != 0)
                    reply = LaunchStatus.ERROR;
            }
            catch (Exception ex)
            {
                reply = LaunchStatus.ERROR;
                LastError = ex;
            }
            return (reply);
        }
    }
}
