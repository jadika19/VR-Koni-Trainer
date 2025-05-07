using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.Cutting
{
        public class CutoutSegment
        {
            public List<RaycastHit> LeftHits;
            public List<RaycastHit> RightHits;
            public List<Vector3> SegmentedVertices;
        }
}
