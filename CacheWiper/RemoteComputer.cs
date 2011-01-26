using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Xml;
using System.IO;
using log4net;

namespace CacheWiper
{
    class RemoteComputer
    {
        private static readonly log4net.ILog _log = log4net.LogManager.GetLogger(
            System.Reflection.MethodBase.GetCurrentMethod().DeclaringType
            );

        private int _days = 90;

        public int Days
        {
            get { return _days; }
            set { _days = value; }
        }
        private string _name = null;

        public string Name
        {
            get { return _name; }
            set { _name = value; }
        }

        public RemoteComputer(XmlNode node)
        {
            _days = int.Parse(node.Attributes["deleteAfterDays"].Value.Trim());
            _name = node.Attributes["name"].Value;
        }


        internal void WipeCache()
        {
            bool safteySwitchEnabled = true;
            bool useCreatedDate = true;
            safteySwitchEnabled = ConfigurationSettings.AppSettings["safetySwitch"].ToLower() == "true";
            useCreatedDate = ConfigurationSettings.AppSettings["useDateCreated"].ToLower() == "true";

            DateTime oldestDate = DateTime.Now.Subtract(TimeSpan.FromDays(_days)); 
            EmptyRecycleBinsOnComputer(safteySwitchEnabled, useCreatedDate, oldestDate); 
            DeleteUsersTempFiles(safteySwitchEnabled, useCreatedDate, oldestDate);
        }

        private void EmptyRecycleBinsOnComputer(bool safteySwitchEnabled, bool useCreatedDate, DateTime oldestDate)
        {
            //win7, vista?
            EmptyRecycleBinsOnComputerGeneric(safteySwitchEnabled, useCreatedDate, oldestDate, @"\\" + _name + @"\c$\$Recycle.bin");
            //xp
            EmptyRecycleBinsOnComputerGeneric(safteySwitchEnabled, useCreatedDate, oldestDate, @"\\" + _name + @"\c$\Recycler");
         }


        private void EmptyRecycleBinsOnComputerGeneric(bool safteySwitchEnabled, bool useCreatedDate, DateTime oldestDate, string path)
        {   
            _log.Info("Emptying Recycle Bins at: " + path);
            try
            {
                if (Directory.Exists(path))
                {
                    DeleteFiles(safteySwitchEnabled, useCreatedDate, oldestDate, path, @"*.*", true);
                }
                else 
                {
                    _log.Warn("Recycle Bins not found at: " + path);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                _log.Warn("UnauthorizedAccessException encountered accessing " + path);
            }

        }

        private List<string> GetTempFilePathsForWin7()
        {
            string path = @"\\" + _name + @"\C$\Users\";
            string tempFileLocationInUsersProfile = @"\Local Settings\Temp\";
            return GetTempFilePathsGeneric(path, tempFileLocationInUsersProfile);
        }

        private List<string> GetTempFilePathsForXP()
        {
            string path = @"\\" + _name + @"\C$\Documents and Settings\";
            string tempFileLocationInUsersProfile = @"\Local Settings\Temp\";
            return GetTempFilePathsGeneric(path, tempFileLocationInUsersProfile);
        }

        private List<string> GetTempFilePathsGeneric(string path, string tempFileLocationInUsersProfile)
        {
            List<string> paths = new List<string>();
            //get paths for each user in Documents and Settings for XP
            DirectoryInfo dir = new DirectoryInfo(path);
            try
            {
                if (dir.Exists)
                {
                    DirectoryInfo[] userDirectories = dir.GetDirectories();
                    for (int i = 0; i < userDirectories.Length; i++)
                    {
                        paths.Add(path + userDirectories[i].Name + tempFileLocationInUsersProfile);
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                _log.Warn("UnauthorizedAccessException encountered accessing " + path);
            }
            return paths;
        }

        private void DeleteUsersTempFiles(bool safteySwitchEnabled, bool useCreatedDate, DateTime oldestDate)
        {
            List<string> paths = GetTempFilePathsForXP();
            paths.AddRange(GetTempFilePathsForWin7());

            foreach (string path in paths)
            {
                if (Directory.Exists(path))
                {
                    DeleteFiles(safteySwitchEnabled, useCreatedDate, oldestDate, path, @"*.*", true);
                }
            }
        }

        //Generic delete method; This is where the real work gets done and files are actually deleted
        internal void DeleteFiles(bool safteySwitchEnabled, bool useCreatedDate, DateTime oldestDate, string path, string searchPattern, bool recursive)
        {
            DirectoryInfo dir = new DirectoryInfo(path);
            FileInfo[] files = null;
            _log.Info("Processing path: " + path);
            if (recursive)
            {
                files = dir.GetFiles(searchPattern, SearchOption.AllDirectories);
            }
            else
            {
                files = dir.GetFiles(searchPattern, SearchOption.TopDirectoryOnly);
            }
            _log.Info("Files in directory structure (ignoring age, matching "+searchPattern+"): " + files.Length);

            int filesDeleted = 0;

            if (safteySwitchEnabled && files.Length>0)
            {
                _log.Warn("Safety is enabled - NO FILES WILL BE DELETED");
            }

            foreach (FileInfo file in files)
            {
                try
                {
                    bool fileIsOld = false;
                    if (useCreatedDate && file.CreationTime < oldestDate)
                    {
                        fileIsOld = true;
                    }
                    else if (!useCreatedDate && file.LastWriteTime < oldestDate)
                    {
                        fileIsOld = true;
                    }
                    else
                    {
                        fileIsOld = false;  //yes, this is redundant.
                    }

                    if (fileIsOld)
                    {
                        if (!safteySwitchEnabled)
                        {
                            file.Delete();
                            _log.Debug("Deleted: " + file.FullName);
                        }
                        else
                        {
                            _log.Debug("File would have been deleted: " + file.FullName);
                        }
                        filesDeleted++;
                    }
                }
                catch (Exception ex)
                {
                    _log.Error("An error was encountered deleting " + file.FullName + " " + ex.Message);
                }
            }
            if (safteySwitchEnabled && files.Length>0)
            {
                _log.Info(filesDeleted + " files would have been deleted.");
            }
            else if (files.Length > 0)
            {
                _log.Info(filesDeleted + " files deleted.");
            }
        }
    }
}
