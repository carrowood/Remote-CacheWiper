using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Xml;

namespace CacheWiper
{
    /// <summary>
    /// This class implements IConfigurationSectionHandler and allows
    /// us to parse the "plugin" XML nodes found inside App.Config
    /// and return a List of LogPath objects
    /// </summary>
    class RemoteComputerSectionHandler : IConfigurationSectionHandler
    {
        /// <summary>
        /// Constructor that does nothing...
        /// </summary>
        public RemoteComputerSectionHandler()
        {
        }

        #region IConfigurationSectionHandler Members

        /// <summary>
        /// Iterate through all the child nodes
        ///	of the XMLNode that was passed in (by the section handler plumbin in .NET) 
        /// and extract the information into a list of DataLayer objects
        ///	</summary>
        /// <param name="parent"></param>
        /// <param name="configContext"></param>
        /// <param name="section">The XML section we will iterate against</param>
        /// <returns></returns>
        public object Create(object parent, object configContext, System.Xml.XmlNode section)
        {
            //Initialize the list of datalayers
            List<RemoteComputer> rcs = new List<RemoteComputer>();
            //Select the layer nodes
            foreach (XmlNode n in section.SelectNodes("//remoteComputer"))
            {
                RemoteComputer rc = new RemoteComputer(n);
                rcs.Add(rc);
            }
            return rcs;
        }

        #endregion
    }

}
