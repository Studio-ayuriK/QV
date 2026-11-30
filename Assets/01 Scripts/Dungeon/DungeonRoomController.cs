using UnityEngine;

public class DungeonRoomController : MonoBehaviour
{
    [SerializeField]
    private SODungeonRoom _roomData;

    public SODungeonRoom GetRoomData() { return _roomData; }
}
