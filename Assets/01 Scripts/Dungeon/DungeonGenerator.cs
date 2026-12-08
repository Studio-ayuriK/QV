using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;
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

    public void Generate() {
        // 방 프리팹 일괄 로드
        Object[] roomArrStart    = Resources.LoadAll(_prefabPathRoomStart, typeof(GameObject));
        Object[] roomArrOneWay   = Resources.LoadAll(_prefabPathRoomOneWay, typeof(GameObject));
        Object[] roomArrTwoWay   = Resources.LoadAll(_prefabPathRoomTwoWay, typeof(GameObject));
        Object[] roomArrThreeWay = Resources.LoadAll(_prefabPathRoomThreeWay, typeof(GameObject));

        _numGateSurplusLimit = roomArrOneWay.Length;

        // 시작 지점 방 우선 선정
        Object startRoomPrefab = roomArrStart[Random.Range(0, roomArrStart.Length)];
        GameObject startRoom = Object.Instantiate(startRoomPrefab) as GameObject;
        startRoom.name = startRoomPrefab.name;

        SODungeonRoom startRoomData = startRoom.GetComponent<DungeonRoomController>().GetRoomData();
        _numGateTotal += startRoomData.gateData.Count;
        _numGateSurplus += startRoomData.gateData.Count;

        // 사용할 방 개수 결정
        while (true) {
            if (roomArrTwoWay.Length == _numRoomTwoWay &&
                roomArrThreeWay.Length == _numRoomThreeWay) {
                break;
            }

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
        }
        _numRoomOneWay = _numGateSurplus;

        Queue<KeyValuePair<Transform, GateData>> gateQueue = new();
        foreach (GateData gate in startRoomData.gateData) {
            gateQueue.Enqueue(new(startRoom.transform, gate));
        }

        // 방 중복을 피하기 위한 확인용 (일단 말단 방은 제외.)
        HashSet<int> instantiatedRoomIndexTwoWay = new();
        HashSet<int> instantiatedRoomIndexThreeWay = new();

        while (gateQueue.Count > 0) {
            KeyValuePair<Transform, GateData> gatePair = gateQueue.Peek();
            gateQueue.Dequeue();

            GateData gateData = gatePair.Value;
            Vector3 roomPos = gatePair.Key.position;
            Vector3 gatePos = roomPos + gateData.gateLocalPosition;
            GateDirection targetGateDir = GateDirection.PosZ;
            switch (gateData.gateDirection) {
                case GateDirection.PosZ:
                    targetGateDir = GateDirection.NegZ;
                    break;
                case GateDirection.NegZ:
                    targetGateDir = GateDirection.PosZ;
                    break;
                case GateDirection.PosX:
                    targetGateDir = GateDirection.NegX;
                    break;
                case GateDirection.NegX:
                    targetGateDir = GateDirection.PosX;
                    break;
            }

            // 말단 방들을 제외한 중간방들
            if (_numRoomTwoWay > 0 || _numRoomThreeWay > 0) {
                int roomType = Random.Range(0, 2);

                // 지금은 예외상황 없이 roomType이 정해지면 반드시 방 생성을 성공을 거의 무조건 기대중임.
                // 때문에 생성 실패시 그냥 방 생성을 포기하는 방식으로 코드를 짜둠.
                // 마음에 안드니까 수정 염두
                switch (roomType) {
                    case 0:
                        if (_numRoomTwoWay > 0) {
                            --_numRoomTwoWay;
                            GenerateIndividualRoom(
                                gatePos, 
                                targetGateDir, 
                                gatePair, 
                                ref gateQueue, 
                                roomArrTwoWay, 
                                ref instantiatedRoomIndexTwoWay);
                            break;
                        }
                        else
                            goto case 1;

                    case 1:
                        if (_numRoomThreeWay > 0) {
                            --_numRoomThreeWay;
                            GenerateIndividualRoom(
                                gatePos, 
                                targetGateDir, 
                                gatePair, 
                                ref gateQueue, 
                                roomArrThreeWay, 
                                ref instantiatedRoomIndexThreeWay);
                            break;
                        }
                        else
                            goto case 0;
                }
            }
            // 말단 방들
            else {
                GenerateIndividualRoom(
                    gatePos,
                    targetGateDir,
                    gatePair,
                    ref gateQueue,
                    roomArrOneWay,
                    ref Unsafe.NullRef<HashSet<int>>());
            }
        }
    }

    private void GenerateIndividualRoom(Vector3 gatePos, GateDirection targetGateDir,
        KeyValuePair<Transform, GateData> gatePair, ref Queue<KeyValuePair<Transform, GateData>> gateQueue,
        Object[] roomArr, ref HashSet<int> instantiatedRoomIdices) {
        int roomIdx = Random.Range(0, roomArr.Length);
        int initIdx = roomIdx;

        while (true) {
            bool flag = false;
            bool isDuplicateAvailable = Unsafe.IsNullRef(ref instantiatedRoomIdices);
            bool isInstantiateAvailable = isDuplicateAvailable ? true : !instantiatedRoomIdices.Contains(roomIdx);
            if (isInstantiateAvailable) {
                SODungeonRoom roomData = roomArr[roomIdx].GetComponent<DungeonRoomController>().GetRoomData();

                foreach (var contenderGate in roomData.gateData) {
                    if (contenderGate.gateDirection == targetGateDir) {
                        flag = true;
                        if (!isDuplicateAvailable)
                            instantiatedRoomIdices.Add(roomIdx);

                        GameObject nextRoomObj = Object.Instantiate(roomArr[roomIdx]) as GameObject;
                        nextRoomObj.name = roomArr[roomIdx].name;
                        nextRoomObj.transform.position = gatePos - contenderGate.gateLocalPosition;

                        foreach (var nextGate in roomData.gateData) {
                            if (contenderGate.gateLocalPosition == nextGate.gateLocalPosition) continue;
                            gateQueue.Enqueue(new(nextRoomObj.transform, nextGate));
                        }

                        break;
                    }
                }
            }

            if (flag) break;
            else {
                roomIdx = (roomIdx + 1) % roomArr.Length;

                // 방 생성 실패 (한바퀴 돌았음에도 마땅한 후보 탐색 실패)
                // 그대로 다시 게이트 데이터 큐에 넣기
                if (initIdx == roomIdx) {
                    gateQueue.Enqueue(gatePair);
                    break;
                }
            }
        }
    }
}
