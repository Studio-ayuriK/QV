using System.Collections.Generic;
using UnityEngine;
using static SODungeonRoom;

public class DungeonGenerator
{
    private int _numGateTotal = 0;          // 총 통로
    private int _numGateSurplus = 0;        // 이어야하는 통로
    private int _numGateSurplusLimit = 0;

    private int _numRoomOneWay = 0;
    private int _numRoomTwoWay = 0;
    private int _numRoomThreeWay = 0;

    private const string _prefabPathRoomStart = "Prefabs/DungeonRooms/Start";
    private const string _prefabPathRoomOneWay = "Prefabs/DungeonRooms/1Way";
    private const string _prefabPathRoomTwoWay = "Prefabs/DungeonRooms/2Way";
    private const string _prefabPathRoomThreeWay = "Prefabs/DungeonRooms/3Way";

    // Ground 타일 한 칸의 XZ 크기
    private const float _cellSize = 2f;

    private HashSet<KeyValuePair<int, int>> _occupiedCells = new();
    private readonly Dictionary<GameObject, List<Vector3>> _roomGroundPositions = new();

    public void Generate() {
        _occupiedCells.Clear();
        _roomGroundPositions.Clear();
        _numGateTotal = 0;
        _numGateSurplus = 0;
        _numRoomOneWay = 0;
        _numRoomTwoWay = 0;
        _numRoomThreeWay = 0;

        // 방 프리팹 일괄 로드
        GameObject[] roomArrStart    = Resources.LoadAll<GameObject>(_prefabPathRoomStart);
        GameObject[] roomArrOneWay   = Resources.LoadAll<GameObject>(_prefabPathRoomOneWay);
        GameObject[] roomArrTwoWay   = Resources.LoadAll<GameObject>(_prefabPathRoomTwoWay);
        GameObject[] roomArrThreeWay = Resources.LoadAll<GameObject>(_prefabPathRoomThreeWay);

        if (roomArrStart.Length == 0 || roomArrOneWay.Length == 0) {
            Debug.LogWarning("시작 방 또는 말단 방 프리팹이 없습니다.");
            return;
        }

        _numGateSurplusLimit = roomArrOneWay.Length;

        // 시작 지점 방 우선 선정
        GameObject startRoomPrefab = roomArrStart[Random.Range(0, roomArrStart.Length)];
        if (!TryGetRoomCells(startRoomPrefab, Vector3.zero, out var startCells)) {
            Debug.LogWarning("시작 방에 Ground 타일이 없습니다.");
            return;
        }

        GameObject startRoom = Object.Instantiate(startRoomPrefab, Vector3.zero, Quaternion.identity);
        startRoom.name = startRoomPrefab.name;
        _occupiedCells.UnionWith(startCells);

        SODungeonRoom startRoomData = startRoom.GetComponent<DungeonRoomController>().GetRoomData();
        _numGateTotal += startRoomData.gateData.Count;
        _numGateSurplus += startRoomData.gateData.Count;

        // 사용할 방 개수 결정
        while (true) {
            if (roomArrThreeWay.Length > _numRoomThreeWay &&
                _numGateSurplus < _numGateSurplusLimit) {
                ++_numRoomThreeWay;
                _numGateTotal += 2;
                _numGateSurplus += 1;
            }
            else if (roomArrTwoWay.Length > _numRoomTwoWay) {
                ++_numRoomTwoWay;
                _numGateTotal += 1;
            }
            else {
                break;
            }
        }
        _numRoomOneWay = _numGateSurplus;

        Queue<KeyValuePair<Transform, GateData>> gateQueue = new();
        foreach (GateData gate in startRoomData.gateData) {
            gateQueue.Enqueue(new(startRoom.transform, gate));
        }

        HashSet<int> instantiatedRoomIndexTwoWay = new();
        HashSet<int> instantiatedRoomIndexThreeWay = new();

        while (gateQueue.Count > 0) {
            KeyValuePair<Transform, GateData> gatePair = gateQueue.Dequeue();
            GateData gateData = gatePair.Value;
            Vector3 gatePos = gatePair.Key.TransformPoint(gateData.gateLocalPosition);
            GateDirection targetGateDir = GetOppositeDirection(gateData.gateDirection);

            // 선택한 중간 방이 배치되지 않으면 다른 종류도 확인
            bool tryTwoWayFirst = Random.Range(0, 2) == 0;
            bool generated = false;
            for (int i = 0; i < 2 && !generated; ++i) {
                bool isTwoWay = i == 0 ? tryTwoWayFirst : !tryTwoWayFirst;
                if (isTwoWay && _numRoomTwoWay > 0) {
                    generated = GenerateIndividualRoom(gatePos, targetGateDir, ref gateQueue,
                        roomArrTwoWay, instantiatedRoomIndexTwoWay);
                    if (generated) --_numRoomTwoWay;
                }
                else if (!isTwoWay && _numRoomThreeWay > 0) {
                    generated = GenerateIndividualRoom(gatePos, targetGateDir, ref gateQueue,
                        roomArrThreeWay, instantiatedRoomIndexThreeWay);
                    if (generated) --_numRoomThreeWay;
                }
            }

            // 중간 방을 놓을 수 없는 통로는 말단 방으로 마무리
            if (!generated && _numRoomOneWay > 0) {
                generated = GenerateIndividualRoom(gatePos, targetGateDir, ref gateQueue, roomArrOneWay, null);
                if (generated) --_numRoomOneWay;
            }

            // 모든 후보가 실패한 통로는 다시 큐에 넣지 않음
            if (!generated) {
                Debug.LogWarning($"통로 {gatePos}에 배치할 수 있는 방이 없습니다.");
            }
        }
    }

    private GateDirection GetOppositeDirection(GateDirection direction) {
        switch (direction) {
            case GateDirection.PosZ: return GateDirection.NegZ;
            case GateDirection.NegZ: return GateDirection.PosZ;
            case GateDirection.PosX: return GateDirection.NegX;
            case GateDirection.NegX: return GateDirection.PosX;
            default: return direction;
        }
    }

    private bool GenerateIndividualRoom(Vector3 gatePos, GateDirection targetGateDir,
        ref Queue<KeyValuePair<Transform, GateData>> gateQueue, GameObject[] roomArr,
        HashSet<int> instantiatedRoomIndices) {
        if (roomArr.Length == 0) return false;

        int roomIdx = Random.Range(0, roomArr.Length);
        for (int i = 0; i < roomArr.Length; ++i, roomIdx = (roomIdx + 1) % roomArr.Length) {
            if (instantiatedRoomIndices != null && instantiatedRoomIndices.Contains(roomIdx)) continue;

            GameObject roomPrefab = roomArr[roomIdx];
            SODungeonRoom roomData = roomPrefab.GetComponent<DungeonRoomController>().GetRoomData();
            foreach (GateData contenderGate in roomData.gateData) {
                if (contenderGate.gateDirection != targetGateDir) continue;

                Vector3 roomPos = gatePos - contenderGate.gateLocalPosition;
                if (!TryGetRoomCells(roomPrefab, roomPos, out var roomCells) ||
                    _occupiedCells.Overlaps(roomCells)) continue;

                GameObject nextRoomObj = Object.Instantiate(roomPrefab, roomPos, Quaternion.identity);
                nextRoomObj.name = roomPrefab.name;
                _occupiedCells.UnionWith(roomCells);
                instantiatedRoomIndices?.Add(roomIdx);

                foreach (GateData nextGate in roomData.gateData) {
                    if (contenderGate.gateLocalPosition == nextGate.gateLocalPosition) continue;
                    gateQueue.Enqueue(new(nextRoomObj.transform, nextGate));
                }

                return true;
            }
        }

        return false;
    }

    private bool TryGetRoomCells(GameObject roomPrefab, Vector3 roomPos,
        out HashSet<KeyValuePair<int, int>> cells) {
        cells = new();

        if (!_roomGroundPositions.TryGetValue(roomPrefab, out List<Vector3> groundPositions)) {
            groundPositions = new();
            AddGroundPositions(roomPrefab.transform, "FirstFloor/Ground", groundPositions);
            AddGroundPositions(roomPrefab.transform, "SecondFloor/Ground", groundPositions);
            _roomGroundPositions.Add(roomPrefab, groundPositions);
        }

        foreach (Vector3 localPosition in groundPositions) {
            Vector3 position = roomPos + localPosition;
            int x = Mathf.FloorToInt(position.x / _cellSize);
            int z = Mathf.FloorToInt(position.z / _cellSize);
            cells.Add(new(x, z));
        }

        return cells.Count > 0;
    }

    private void AddGroundPositions(Transform room, string groundPath, List<Vector3> positions) {
        Transform ground = room.Find(groundPath);
        if (ground == null) return;

        foreach (Transform tile in ground) {
            positions.Add(room.InverseTransformPoint(tile.position));
        }
    }
}
