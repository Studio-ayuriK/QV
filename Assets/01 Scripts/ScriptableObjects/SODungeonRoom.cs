using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SODungeonRoom", menuName = "Scriptable Objects/DungeonRoomData")]
public class SODungeonRoom : ScriptableObject {
    public enum GateDirection {
        PosZ,
        NegZ,
        PosX,
        NegX
    }

    [Serializable]
    public struct GateData {
        public GateDirection gateDirection;
        public Vector3 gateLocalPosition;
    }

    public List<GateData> gateData;
    public Vector3 roomSize;
}
