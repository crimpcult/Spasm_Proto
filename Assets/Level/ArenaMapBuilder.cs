using UnityEngine;
using System.Collections.Generic;

// Builds a graybox arena layout at runtime from a reference top-down
// screenshot ("Example Map.jpg"): two symmetric main rooms with raised
// center pads, joined by a central corridor with two raised marker
// pads, each main room branching to three satellites - a tall north
// tower/shaft, a far side room, and a south room - mirrored left/right.
//
// This intentionally matches room shapes/connections/relative scale
// and verticality, not the reference's curved corridors or trim detail
// - that level of polish needs a level artist working in-editor with
// ProBuilder, not blind code generation. Everything is plain boxes.
public class ArenaMapBuilder : MonoBehaviour
{
    private enum Side
    {
        Red,
        Blue,
        Neutral
    }

    [System.Serializable]
    private struct RoomDef
    {
        public string name;
        public Vector2 center;
        public Vector2 size;
        public float northDoorWidth;
        public float southDoorWidth;
        public float eastDoorWidth;
        public float westDoorWidth;
        public bool raisedCenterPad;
        public float wallHeightOverride;
        public Side side;
    }

    private struct CorridorDef
    {
        public Vector2 start;
        public Vector2 end;
        public float width;
        public Side side;
    }

    [Header("Dimensions")]
    public float wallHeight = 4f;
    public float towerWallHeight = 10f;
    public float wallThickness = 0.4f;
    public float floorThickness = 0.3f;
    public float padHeight = 0.4f;

    private Material redMaterial;
    private Material blueMaterial;
    private Material neutralMaterial;
    private Material padMaterial;

    private void Start()
    {
        BuildMaterials();
        BuildMap();
    }

    private void BuildMaterials()
    {
        redMaterial = CreateMaterial(new Color(0.45f, 0.12f, 0.1f));
        blueMaterial = CreateMaterial(new Color(0.1f, 0.16f, 0.3f));
        neutralMaterial = CreateMaterial(new Color(0.3f, 0.3f, 0.32f));
        padMaterial = CreateMaterial(new Color(0.6f, 0.5f, 0.15f));
    }

    private Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;

        return material;
    }

    private void BuildMap()
    {
        List<RoomDef> rooms = DefineRooms();
        List<CorridorDef> corridors = DefineCorridors();

        foreach (RoomDef room in rooms)
        {
            BuildRoom(room);
        }

        foreach (CorridorDef corridor in corridors)
        {
            BuildCorridor(corridor);
        }

        // Raised marker pads along the central corridor, echoing the
        // circular pad features between the two main rooms in the
        // reference image.
        BuildPad(new Vector3(-5f, 0f, 0f), 3f);
        BuildPad(new Vector3(5f, 0f, 0f), 3f);
    }

    private List<RoomDef> DefineRooms()
    {
        List<RoomDef> rooms = new List<RoomDef>();

        rooms.Add(new RoomDef
        {
            name = "RoomA",
            center = new Vector2(-20f, 0f),
            size = new Vector2(18f, 16f),
            northDoorWidth = 3f,
            southDoorWidth = 3f,
            eastDoorWidth = 4f,
            westDoorWidth = 3f,
            raisedCenterPad = true,
            side = Side.Red
        });

        rooms.Add(new RoomDef
        {
            name = "RoomB",
            center = new Vector2(20f, 0f),
            size = new Vector2(18f, 16f),
            northDoorWidth = 3f,
            southDoorWidth = 3f,
            eastDoorWidth = 3f,
            westDoorWidth = 4f,
            raisedCenterPad = true,
            side = Side.Blue
        });

        rooms.Add(new RoomDef
        {
            name = "TowerA",
            center = new Vector2(-20f, 18f),
            size = new Vector2(6f, 6f),
            southDoorWidth = 3f,
            wallHeightOverride = towerWallHeight,
            side = Side.Red
        });

        rooms.Add(new RoomDef
        {
            name = "TowerB",
            center = new Vector2(20f, 18f),
            size = new Vector2(6f, 6f),
            southDoorWidth = 3f,
            wallHeightOverride = towerWallHeight,
            side = Side.Blue
        });

        rooms.Add(new RoomDef
        {
            name = "FarRoomA",
            center = new Vector2(-38f, 2f),
            size = new Vector2(8f, 8f),
            eastDoorWidth = 3f,
            side = Side.Red
        });

        rooms.Add(new RoomDef
        {
            name = "FarRoomB",
            center = new Vector2(38f, 2f),
            size = new Vector2(8f, 8f),
            westDoorWidth = 3f,
            side = Side.Blue
        });

        rooms.Add(new RoomDef
        {
            name = "BottomRoomA",
            center = new Vector2(-20f, -18f),
            size = new Vector2(10f, 8f),
            northDoorWidth = 3f,
            side = Side.Red
        });

        rooms.Add(new RoomDef
        {
            name = "BottomRoomB",
            center = new Vector2(20f, -18f),
            size = new Vector2(10f, 8f),
            northDoorWidth = 3f,
            side = Side.Blue
        });

        return rooms;
    }

    private List<CorridorDef> DefineCorridors()
    {
        List<CorridorDef> corridors = new List<CorridorDef>();

        corridors.Add(new CorridorDef { start = new Vector2(-11f, 0f), end = new Vector2(11f, 0f), width = 4f, side = Side.Neutral });
        corridors.Add(new CorridorDef { start = new Vector2(-20f, 8f), end = new Vector2(-20f, 15f), width = 3f, side = Side.Red });
        corridors.Add(new CorridorDef { start = new Vector2(20f, 8f), end = new Vector2(20f, 15f), width = 3f, side = Side.Blue });
        corridors.Add(new CorridorDef { start = new Vector2(-29f, 2f), end = new Vector2(-34f, 2f), width = 3f, side = Side.Red });
        corridors.Add(new CorridorDef { start = new Vector2(29f, 2f), end = new Vector2(34f, 2f), width = 3f, side = Side.Blue });
        corridors.Add(new CorridorDef { start = new Vector2(-20f, -8f), end = new Vector2(-20f, -14f), width = 3f, side = Side.Red });
        corridors.Add(new CorridorDef { start = new Vector2(20f, -8f), end = new Vector2(20f, -14f), width = 3f, side = Side.Blue });

        return corridors;
    }

    private void BuildRoom(RoomDef room)
    {
        float wallH = room.wallHeightOverride > 0f ? room.wallHeightOverride : wallHeight;

        float hw = room.size.x / 2f;
        float hd = room.size.y / 2f;

        Material material = GetMaterial(room.side);

        // Floor.
        BuildBox(
            new Vector3(room.center.x, -floorThickness / 2f, room.center.y),
            new Vector3(room.size.x, floorThickness, room.size.y),
            material
        );

        // North / south walls run along X, at fixed Z.
        BuildAxisWalls(
            room.size.x,
            room.northDoorWidth,
            wallH,
            offset => new Vector3(room.center.x + offset, wallH / 2f, room.center.y + hd),
            isHorizontal: true,
            material
        );

        BuildAxisWalls(
            room.size.x,
            room.southDoorWidth,
            wallH,
            offset => new Vector3(room.center.x + offset, wallH / 2f, room.center.y - hd),
            isHorizontal: true,
            material
        );

        // East / west walls run along Z, at fixed X.
        BuildAxisWalls(
            room.size.y,
            room.eastDoorWidth,
            wallH,
            offset => new Vector3(room.center.x + hw, wallH / 2f, room.center.y + offset),
            isHorizontal: false,
            material
        );

        BuildAxisWalls(
            room.size.y,
            room.westDoorWidth,
            wallH,
            offset => new Vector3(room.center.x - hw, wallH / 2f, room.center.y + offset),
            isHorizontal: false,
            material
        );

        if (room.raisedCenterPad)
        {
            BuildPad(new Vector3(room.center.x, 0f, room.center.y), 4f);
        }
    }

    // Builds either one full wall segment (no door) or two segments
    // flanking a centered doorway gap, along whichever axis the wall
    // runs on.
    private void BuildAxisWalls(
        float fullLength,
        float doorWidth,
        float wallH,
        System.Func<float, Vector3> positionAtOffset,
        bool isHorizontal,
        Material material)
    {
        foreach ((float offset, float length) in ComputeWallSegments(fullLength, doorWidth))
        {
            Vector3 center = positionAtOffset(offset);

            Vector3 size = isHorizontal
                ? new Vector3(length, wallH, wallThickness)
                : new Vector3(wallThickness, wallH, length);

            BuildBox(center, size, material);
        }
    }

    private List<(float offset, float length)> ComputeWallSegments(
        float fullLength,
        float doorWidth)
    {
        List<(float, float)> segments = new List<(float, float)>();

        if (doorWidth <= 0f)
        {
            segments.Add((0f, fullLength));
            return segments;
        }

        if (doorWidth >= fullLength)
        {
            return segments;
        }

        float sideLength = (fullLength - doorWidth) / 2f;

        if (sideLength > 0.05f)
        {
            segments.Add((-(doorWidth / 2f + sideLength / 2f), sideLength));
            segments.Add((doorWidth / 2f + sideLength / 2f, sideLength));
        }

        return segments;
    }

    private void BuildCorridor(CorridorDef corridor)
    {
        Material material = GetMaterial(corridor.side);

        bool horizontal =
            Mathf.Abs(corridor.start.y - corridor.end.y) < 0.01f;

        if (horizontal)
        {
            float minX = Mathf.Min(corridor.start.x, corridor.end.x);
            float maxX = Mathf.Max(corridor.start.x, corridor.end.x);
            float length = maxX - minX;
            float centerX = (minX + maxX) / 2f;
            float centerZ = corridor.start.y;

            BuildBox(
                new Vector3(centerX, -floorThickness / 2f, centerZ),
                new Vector3(length, floorThickness, corridor.width),
                material
            );

            BuildBox(
                new Vector3(centerX, wallHeight / 2f, centerZ - corridor.width / 2f),
                new Vector3(length, wallHeight, wallThickness),
                material
            );

            BuildBox(
                new Vector3(centerX, wallHeight / 2f, centerZ + corridor.width / 2f),
                new Vector3(length, wallHeight, wallThickness),
                material
            );
        }
        else
        {
            float minZ = Mathf.Min(corridor.start.y, corridor.end.y);
            float maxZ = Mathf.Max(corridor.start.y, corridor.end.y);
            float length = maxZ - minZ;
            float centerZ = (minZ + maxZ) / 2f;
            float centerX = corridor.start.x;

            BuildBox(
                new Vector3(centerX, -floorThickness / 2f, centerZ),
                new Vector3(corridor.width, floorThickness, length),
                material
            );

            BuildBox(
                new Vector3(centerX - corridor.width / 2f, wallHeight / 2f, centerZ),
                new Vector3(wallThickness, wallHeight, length),
                material
            );

            BuildBox(
                new Vector3(centerX + corridor.width / 2f, wallHeight / 2f, centerZ),
                new Vector3(wallThickness, wallHeight, length),
                material
            );
        }
    }

    private void BuildPad(
        Vector3 localCenter,
        float size)
    {
        BuildBox(
            localCenter + new Vector3(0f, padHeight / 2f, 0f),
            new Vector3(size, padHeight, size),
            padMaterial
        );
    }

    private void BuildBox(
        Vector3 localCenter,
        Vector3 size,
        Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(transform, false);
        box.transform.localPosition = localCenter;
        box.transform.localScale = size;

        box.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private Material GetMaterial(Side side)
    {
        switch (side)
        {
            case Side.Red:
                return redMaterial;

            case Side.Blue:
                return blueMaterial;

            default:
                return neutralMaterial;
        }
    }
}
