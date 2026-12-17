using Game.Presentation.Map;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Terrain
{
    /// <summary>
    /// Shared canonical terrain elevation, Nile riverbed geometry, regional landmarks,
    /// and floodplain queries so all 3D bridges and WorldInteractionController align accurately.
    /// </summary>
    public static class NileGeography
    {
        public static readonly Vector2 FayumCenter = new Vector2(-115f, 420f);
        public static readonly Vector2 MemphisCenter = new Vector2(10f, 485f);
        public static readonly Vector2 SaqqaraCenter = new Vector2(-68f, 485f);

        public static float GetRiverCenterX(float z)
        {
            return -42f + Mathf.Sin(z * 0.014f) * 14f;
        }

        public static float GetRiverHalfWidth(float z)
        {
            float deltaExpand = z > 520f ? Mathf.Min(35f, (z - 520f) * 0.05f) : 0f;
            return 17.5f + Mathf.Cos(z * 0.019f) * 2.2f + deltaExpand;
        }

        public static bool IsInRiverChannel(float x, float z, float marginMeters = 2.0f)
        {
            float dist = Mathf.Abs(x - GetRiverCenterX(z));
            return dist < (GetRiverHalfWidth(z) + marginMeters);
        }

        public static Vector2 GetSettlementWorldPosition(uint settlementId)
        {
            MapPoint2D raw = MapCoordinateConverter.GetHistoricalSettlementPosition(settlementId);
            float cx = raw.X;
            float cz = raw.Y;
            float riverX = GetRiverCenterX(cz);
            float halfW = GetRiverHalfWidth(cz);
            float minSafeX = riverX + halfW + 22f;
            if (cx < minSafeX && cx > riverX - halfW - 22f)
            {
                cx = minSafeX;
            }
            return new Vector2(cx, cz);
        }

        public static Vector2 GetFarmPlotPosition(int slotIndex)
        {
            int row = slotIndex / 2;
            int col = slotIndex % 2;
            float plotZ = -28f + row * 28f;
            float riverX = GetRiverCenterX(plotZ);
            float riverHalfW = GetRiverHalfWidth(plotZ);
            float plotX = riverX - riverHalfW - 22f - col * 28f;
            return new Vector2(plotX, plotZ);
        }

        public static Vector2 GetMonumentWorldPosition(MapPoint2D sitePos, uint projectId)
        {
            float sx = sitePos.X + 52f + ((int)(projectId % 3) - 1) * 14f;
            float sz = sitePos.Y - 42f;
            if (IsInRiverChannel(sx, sz, 15f))
            {
                sx = GetRiverCenterX(sz) + GetRiverHalfWidth(sz) + 32f;
            }
            return new Vector2(sx, sz);
        }

        public static float SampleGroundHeight(float x, float z)
        {
            float riverX = GetRiverCenterX(z);
            float halfW = GetRiverHalfWidth(z);
            float dist = Mathf.Abs(x - riverX);

            if (dist < halfW + 0.6f)
            {
                float t = Mathf.Clamp01(dist / (halfW + 0.6f));
                return -2.8f * (1f - t * t) - 0.15f * t;
            }

            // Fayum Oasis Lake Moeris depression centered at (-115, 420)
            float fayumDist = Mathf.Sqrt((x - FayumCenter.x) * (x - FayumCenter.x) + (z - FayumCenter.y) * (z - FayumCenter.y));
            if (fayumDist < 24f)
            {
                float ft = Mathf.Clamp01(fayumDist / 24f);
                return -1.8f * (1f - ft * ft) - 0.10f * ft;
            }

            // Byblos Levant Mediterranean harbor cove west of quay (x < 326, z near 1000)
            if (z > 940f && z < 1060f && x > 260f && x < 328f)
            {
                float seaT = Mathf.Clamp01((328f - x) / 30f);
                return -0.15f - seaT * 2.2f;
            }

            // Embankment rise from water edge (-0.15m) up to level alluvial floodplain (+0.95m)
            float bankT = Mathf.Clamp01((dist - (halfW + 0.6f)) / 9.5f);
            float smoothBank = bankT * bankT * (3f - 2f * bankT);
            float flatValley = -0.15f + smoothBank * 1.10f;

            // Keep immediate urban plinths level (Thebes, Per-Ramses, Memphis, Byblos, Timna)
            float cityDist = Mathf.Sqrt(x * x + z * z);
            float memphisDist = Mathf.Sqrt((x - MemphisCenter.x) * (x - MemphisCenter.x) + (z - MemphisCenter.y) * (z - MemphisCenter.y));
            float byblosDist = Mathf.Sqrt((x - 350f) * (x - 350f) + (z - 1000f) * (z - 1000f));
            float timnaDist = Mathf.Sqrt((x - 250f) * (x - 250f) + (z - 500f) * (z - 500f));
            float minUrbanDist = Mathf.Min(Mathf.Min(cityDist, memphisDist), Mathf.Min(byblosDist, timnaDist));
            float cityFlatten = Mathf.Clamp01((minUrbanDist - 45f) / 35f);
            float fayumShoreFlatten = Mathf.Clamp01((fayumDist - 24f) / 28f);
            cityFlatten = Mathf.Min(cityFlatten, fayumShoreFlatten);

            float microSoil = (Mathf.Sin(x * 0.08f) * Mathf.Cos(z * 0.07f) * 0.22f) * cityFlatten;

            // Keep Fayum oasis basin & Levant Byblos coastal apron free of Sahara cliff jumps
            if (fayumDist < 72f)
            {
                return flatValley + microSoil;
            }
            if (byblosDist < 95f && x >= 328f)
            {
                float hillEast = Mathf.Clamp01((x - 378f) / 40f);
                return flatValley + microSoil + hillEast * 8.5f;
            }

            // Desert escarpment plateau rising beyond the floodplain (~110m from river axis)
            float cliffStart = z > 520f ? 150f : 112f;
            float cliffSpan = 55f;
            float plateauT = Mathf.Clamp01((dist - cliffStart) / cliffSpan);
            float smoothPlateau = plateauT * plateauT * (3f - 2f * plateauT);
            float dunes = (Mathf.Sin(x * 0.032f) * Mathf.Cos(z * 0.028f) * 2.4f + Mathf.Sin((x + z) * 0.055f) * 1.1f) * smoothPlateau * cityFlatten;

            // Timna copper canyon height cap so camp courtyard sits cleanly in valley floor
            float plateauRise = smoothPlateau * 14.5f;
            if (timnaDist < 80f)
            {
                plateauRise *= Mathf.Clamp01((timnaDist - 36f) / 44f);
            }

            return flatValley + microSoil + plateauRise + dunes;
        }

        public static Vector3 SampleGroundNormal(float x, float z)
        {
            const float eps = 0.85f;
            float hL = SampleGroundHeight(x - eps, z);
            float hR = SampleGroundHeight(x + eps, z);
            float hD = SampleGroundHeight(x, z - eps);
            float hU = SampleGroundHeight(x, z + eps);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }

        public static GameObject SpawnGrounded(GameObject prefab, Transform parent, string name, float x, float z, float yawDeg, float scaleMult = 1f, float yOffset = 0f)
        {
            float y = SampleGroundHeight(x, z) + yOffset;
            return SpawnAt(prefab, parent, name, new Vector3(x, y, z), yawDeg, scaleMult);
        }

        public static GameObject SpawnAt(GameObject prefab, Transform parent, string name, Vector3 pos, float yawDeg, float scaleMult = 1f)
        {
            GameObject go = prefab != null ? Object.Instantiate(prefab) : new GameObject(name);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            if (Mathf.Abs(scaleMult - 1f) > 0.001f)
            {
                go.transform.localScale = go.transform.localScale * scaleMult;
            }
            return go;
        }
    }
}
