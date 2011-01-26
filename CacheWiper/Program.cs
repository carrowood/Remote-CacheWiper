using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using log4net;

namespace CacheWiper
{
    class Program
    {
        private static readonly log4net.ILog _log = log4net.LogManager.GetLogger(
            System.Reflection.MethodBase.GetCurrentMethod().DeclaringType
            );

        static void Main(string[] args)
        {
            try
            {
                _log.Info("Service initializing...");

                Assembly myAssembly = Assembly.GetExecutingAssembly();
                AssemblyName myAssemblyName = myAssembly.GetName();

                _log.InfoFormat(
                    CultureInfo.CurrentCulture,
                    "Application Version: {0}; Framework version: {1}",
                    myAssemblyName.Version.ToString(),
                    Environment.Version
                    );

                List<RemoteComputer> remoteComputers = (List<RemoteComputer>)ConfigurationSettings.GetConfig("remoteComputers");
                foreach (RemoteComputer remoteComputer in remoteComputers)
                {
                    _log.Info("Deleting from " + remoteComputer.Name + " cached files older than "
                        + remoteComputer.Days + " days");

                    try
                    {
                        remoteComputer.WipeCache();
                    }
                    catch (Exception ex)
                    {
                        _log.Error("An unhandled exception was encountered processing path " + remoteComputer.Name, ex);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.Fatal("An unhandled exception was encountered.", ex);
            }
        }
    }
}
