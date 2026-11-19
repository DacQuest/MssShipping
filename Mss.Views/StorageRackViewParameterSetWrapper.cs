using DacQuest.DFX.Core.Configuration;
using System;

namespace Mss.Views
{
    [Serializable]
    public class StorageRackViewParameterSetWrapper : XConfigurationParameterSet
    {
        private int _initialCrane = 1;
        private bool _showBinSize = false;
        private bool _showPalletIDs = true;
        private bool _allowBinAttributeEditing = false;
        private string _storageViewName = string.Empty;

        [XConfigurationProperty(
            @"The crane (1-4) shown when the view opens.",
            false,
            DefaultValue = "1",
            PickListValues = "1,2,3,4")]
        public int InitialCrane => _initialCrane;

        [XConfigurationProperty(
            @"true marks Small bins with a dot (and shows it in the legend); false hides the dots.",
            false,
            DefaultValue = "false",
            PickListValues = "true,false")]
        public bool ShowBinSize => _showBinSize;

        [XConfigurationProperty(
            @"true starts the view with the Pallet IDs button checked (each bin shows its Pallet ID); false starts it unchecked.",
            false,
            DefaultValue = "true",
            PickListValues = "true,false")]
        public bool ShowPalletIDs => _showPalletIDs;

        [XConfigurationProperty(
            @"true lets the user right-click a bin to set or clear Pick Only, Audit and Disabled; false turns the right-click menu off.",
            false,
            DefaultValue = "false",
            PickListValues = "true,false")]
        public bool AllowBinAttributeEditing => _allowBinAttributeEditing;

        [XConfigurationProperty(
            @"Name of the Storage View to open when a bin is double-clicked. Blank disables it.",
            false,
            DefaultValue = "")]
        public string StorageViewName => _storageViewName;
    }
}
