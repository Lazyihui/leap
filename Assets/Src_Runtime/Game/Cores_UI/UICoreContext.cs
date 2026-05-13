using System;
using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    public class UICoreContext {

        public AssetModule assetModule;

        public PanelRepository panelRepository;

        public Dictionary<UIRootLevel, Transform> roots;

        public UICoreContext() {
            panelRepository = new PanelRepository();
            roots = new Dictionary<UIRootLevel, Transform>();
        }

    }
}