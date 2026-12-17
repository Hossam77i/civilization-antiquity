using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Rendering
{
    /// <summary>
    /// Utility for generating procedural primitive and ribbon meshes at runtime.
    /// Eliminates external asset loading overhead and produces optimized low-poly geometry
    /// with vertex colors for mobile URP.
    /// </summary>
    public static class ProceduralMeshKit
    {
        public static Mesh CreatePlaneMesh(float width, float length, int resX = 2, int resZ = 2, Color32 color = default)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(255, 255, 255, 255);
            resX = Math.Max(2, resX);
            resZ = Math.Max(2, resZ);

            var mesh = new Mesh { name = "ProceduralPlane" };
            int vertCount = resX * resZ;
            var vertices = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var colors = new Color32[vertCount];
            var normals = new Vector3[vertCount];

            float dx = width / (resX - 1);
            float dz = length / (resZ - 1);
            float hx = width * 0.5f;
            float hz = length * 0.5f;

            for (int z = 0; z < resZ; z++)
            {
                for (int x = 0; x < resX; x++)
                {
                    int i = z * resX + x;
                    vertices[i] = new Vector3(x * dx - hx, 0f, z * dz - hz);
                    uvs[i] = new Vector2((float)x / (resX - 1), (float)z / (resZ - 1));
                    colors[i] = color;
                    normals[i] = Vector3.up;
                }
            }

            int triCount = (resX - 1) * (resZ - 1) * 6;
            var triangles = new int[triCount];
            int ti = 0;
            for (int z = 0; z < resZ - 1; z++)
            {
                for (int x = 0; x < resX - 1; x++)
                {
                    int i0 = z * resX + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + resX;
                    int i3 = i2 + 1;

                    triangles[ti++] = i0;
                    triangles[ti++] = i1;
                    triangles[ti++] = i2;

                    triangles[ti++] = i1;
                    triangles[ti++] = i3;
                    triangles[ti++] = i2;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateBoxMesh(Vector3 size, Color32 color = default)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(255, 255, 255, 255);
            var mesh = new Mesh { name = "ProceduralBox" };

            float hx = size.x * 0.5f;
            float hy = size.y;
            float hz = size.z * 0.5f;

            var vertices = new Vector3[]
            {
                // Top
                new(-hx, hy, -hz), new(hx, hy, -hz), new(hx, hy, hz), new(-hx, hy, hz),
                // Bottom
                new(-hx, 0f, -hz), new(-hx, 0f, hz), new(hx, 0f, hz), new(hx, 0f, -hz),
                // Front
                new(-hx, 0f, -hz), new(hx, 0f, -hz), new(hx, hy, -hz), new(-hx, hy, -hz),
                // Back
                new(-hx, 0f, hz), new(-hx, hy, hz), new(hx, hy, hz), new(hx, 0f, hz),
                // Left
                new(-hx, 0f, -hz), new(-hx, hy, -hz), new(-hx, hy, hz), new(-hx, 0f, hz),
                // Right
                new(hx, 0f, -hz), new(hx, 0f, hz), new(hx, hy, hz), new(hx, hy, -hz)
            };

            var colors = new Color32[vertices.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = color;

            var triangles = new int[]
            {
                // Top
                0, 2, 1, 0, 3, 2,
                // Bottom
                4, 6, 5, 4, 7, 6,
                // Front
                8, 10, 9, 8, 11, 10,
                // Back
                12, 14, 13, 12, 15, 14,
                // Left
                16, 18, 17, 16, 19, 18,
                // Right
                20, 22, 21, 20, 23, 22
            };

            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreatePyramidMesh(float baseWidth, float height, Color32 color = default)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(230, 210, 170, 255);
            var mesh = new Mesh { name = "ProceduralPyramid" };

            float h = baseWidth * 0.5f;
            Vector3 apex = new(0f, height, 0f);
            Vector3 c0 = new(-h, 0f, -h);
            Vector3 c1 = new(h, 0f, -h);
            Vector3 c2 = new(h, 0f, h);
            Vector3 c3 = new(-h, 0f, h);

            var vertices = new Vector3[]
            {
                // North face
                c3, apex, c2,
                // East face
                c2, apex, c1,
                // South face
                c1, apex, c0,
                // West face
                c0, apex, c3,
                // Base
                c0, c1, c2, c0, c2, c3
            };

            var colors = new Color32[vertices.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = color;

            var triangles = new int[]
            {
                0, 1, 2,
                3, 4, 5,
                6, 7, 8,
                9, 10, 11,
                12, 13, 14, 15, 16, 17
            };

            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCylinderMesh(float radius, float height, int segments = 8, Color32 color = default)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(210, 180, 140, 255);
            var mesh = new Mesh { name = "ProceduralCylinder" };
            segments = Math.Max(6, segments);

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Top center and bottom center
            Vector3 topCenter = new(0f, height, 0f);
            Vector3 botCenter = Vector3.zero;

            for (int i = 0; i < segments; i++)
            {
                float angle0 = (float)i / segments * Mathf.PI * 2f;
                float angle1 = (float)(i + 1) / segments * Mathf.PI * 2f;

                float x0 = Mathf.Cos(angle0) * radius;
                float z0 = Mathf.Sin(angle0) * radius;
                float x1 = Mathf.Cos(angle1) * radius;
                float z1 = Mathf.Sin(angle1) * radius;

                Vector3 b0 = new(x0, 0f, z0);
                Vector3 b1 = new(x1, 0f, z1);
                Vector3 t0 = new(x0, height, z0);
                Vector3 t1 = new(x1, height, z1);

                // Wall quad
                int idx = verts.Count;
                verts.Add(b0); verts.Add(t0); verts.Add(t1); verts.Add(b1);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);

                // Top cap triangle
                int tc = verts.Count;
                verts.Add(topCenter); verts.Add(t0); verts.Add(t1);
                tris.Add(tc); tris.Add(tc + 1); tris.Add(tc + 2);

                // Bottom cap triangle
                int bc = verts.Count;
                verts.Add(botCenter); verts.Add(b1); verts.Add(b0);
                tris.Add(bc); tris.Add(bc + 1); tris.Add(bc + 2);
            }

            var colors = new Color32[verts.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = color;

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateRibbonMesh(Vector3[] waypoints, float width, Color32 color = default)
        {
            if (waypoints == null || waypoints.Length < 2) return new Mesh();
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(200, 170, 120, 255);

            var mesh = new Mesh { name = "ProceduralRibbon" };
            int count = waypoints.Length;
            var verts = new Vector3[count * 2];
            var colors = new Color32[count * 2];
            var uvs = new Vector2[count * 2];
            float halfWidth = width * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Vector3 forward;
                if (i == 0) forward = (waypoints[1] - waypoints[0]).normalized;
                else if (i == count - 1) forward = (waypoints[count - 1] - waypoints[count - 2]).normalized;
                else forward = (waypoints[i + 1] - waypoints[i - 1]).normalized;

                Vector3 side = new(-forward.z, 0f, forward.x);
                side = side.normalized * halfWidth;

                int v0 = i * 2;
                int v1 = v0 + 1;

                verts[v0] = waypoints[i] - side;
                verts[v1] = waypoints[i] + side;

                colors[v0] = color;
                colors[v1] = color;

                float vCoord = (float)i / (count - 1);
                uvs[v0] = new Vector2(0f, vCoord);
                uvs[v1] = new Vector2(1f, vCoord);
            }

            var triangles = new int[(count - 1) * 6];
            int ti = 0;
            for (int i = 0; i < count - 1; i++)
            {
                int i0 = i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;

                triangles[ti++] = i0;
                triangles[ti++] = i1;
                triangles[ti++] = i2;

                triangles[ti++] = i1;
                triangles[ti++] = i3;
                triangles[ti++] = i2;
            }

            mesh.vertices = verts;
            mesh.colors32 = colors;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateHeightmappedTerrainChunkMesh(
            float width, 
            float length, 
            int resX, 
            int resZ, 
            int chunkX, 
            int chunkY, 
            Game.Presentation.World.Terrain.BiomeVisualType biome, 
            Game.Presentation.World.Terrain.TerrainElevationClass elevationClass)
        {
            resX = Math.Max(4, resX);
            resZ = Math.Max(4, resZ);

            var mesh = new Mesh { name = $"TerrainChunk_{chunkX}_{chunkY}" };
            int vertCount = resX * resZ;
            var vertices = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var colors = new Color32[vertCount];

            float dx = width / (resX - 1);
            float dz = length / (resZ - 1);
            float hx = width * 0.5f;
            float hz = length * 0.5f;

            Color32 sandColor = new Color32(228, 198, 142, 255);
            Color32 siltColor = new Color32(72, 56, 40, 255);
            Color32 fertileGreen = new Color32(84, 138, 62, 255);
            Color32 deltaMarshGreen = new Color32(44, 126, 52, 255);
            Color32 deltaWetSilt = new Color32(48, 40, 32, 255);
            Color32 fayumOasisGreen = new Color32(52, 136, 56, 255);
            Color32 rockColor = new Color32(148, 128, 110, 255);
            Color32 coastalScrubColor = new Color32(138, 152, 98, 255);

            for (int z = 0; z < resZ; z++)
            {
                for (int x = 0; x < resX; x++)
                {
                    int i = z * resX + x;
                    float localX = x * dx - hx;
                    float localZ = z * dz - hz;
                    float worldX = chunkX * width + localX;
                    float worldZ = chunkY * length + localZ;

                    float distFromNile = Math.Abs(worldX);
                    float nileDepression = 0f;
                    if (distFromNile < 70f)
                    {
                        nileDepression = -0.35f * (1.0f - distFromNile / 70f);
                    }
                    else if (distFromNile < 180f)
                    {
                        nileDepression = 0.25f * (1.0f - (distFromNile - 70f) / 110f);
                    }

                    float duneNoise = 0f;
                    if (distFromNile >= 100f)
                    {
                        float duneWave1 = Mathf.Sin(worldX * 0.035f + Mathf.Sin(worldZ * 0.02f) * 2.5f);
                        float duneWave2 = Mathf.Cos(worldX * 0.07f - worldZ * 0.045f) * 0.5f;
                        duneNoise = (duneWave1 + duneWave2) * 1.5f;
                    }

                    float highlandOffset = elevationClass switch
                    {
                        Game.Presentation.World.Terrain.TerrainElevationClass.Depression => -0.8f,
                        Game.Presentation.World.Terrain.TerrainElevationClass.LowlandRiverPlane => 0.0f,
                        Game.Presentation.World.Terrain.TerrainElevationClass.AlluvialTerrace => 0.6f,
                        Game.Presentation.World.Terrain.TerrainElevationClass.PlateauMesa => 3.2f,
                        Game.Presentation.World.Terrain.TerrainElevationClass.RuggedHighlands => 7.5f,
                        _ => 0.5f
                    };

                    float y = highlandOffset + nileDepression + (highlandOffset > 2.0f ? duneNoise * 1.4f : duneNoise);
                    vertices[i] = new Vector3(localX, y, localZ);
                    uvs[i] = new Vector2((float)x / (resX - 1), (float)z / (resZ - 1));

                    // Regional Biome-Specific Soil & Palette Synthesis
                    switch (biome)
                    {
                        case Game.Presentation.World.Terrain.BiomeVisualType.DeltaWetlandMarsh:
                            float deltaDist = Math.Abs(worldX);
                            float deltaNoise = Mathf.Sin(worldX * 0.06f) * Mathf.Cos(worldZ * 0.05f);
                            if (deltaDist < 45f)
                            {
                                colors[i] = deltaWetSilt;
                            }
                            else if (deltaDist < 160f)
                            {
                                colors[i] = deltaNoise > 0.0f ? deltaMarshGreen : deltaWetSilt;
                            }
                            else
                            {
                                float t = Mathf.Clamp01((deltaDist - 160f) / 60f);
                                colors[i] = (Color32)Color.Lerp(deltaMarshGreen, sandColor, t);
                            }
                            break;

                        case Game.Presentation.World.Terrain.BiomeVisualType.FertileOasis:
                            float dxO = worldX - (-95f);
                            float dzO = worldZ - 420f;
                            float distO = Mathf.Sqrt(dxO * dxO + dzO * dzO);
                            if (distO < 35f)
                            {
                                colors[i] = new Color32(38, 76, 68, 255); // Lake Moeris bed
                            }
                            else if (distO < 80f)
                            {
                                colors[i] = fayumOasisGreen; // Lush oasis cultivation
                            }
                            else
                            {
                                float t = Mathf.Clamp01((distO - 80f) / 40f);
                                colors[i] = (Color32)Color.Lerp(fayumOasisGreen, sandColor, t);
                            }
                            break;

                        case Game.Presentation.World.Terrain.BiomeVisualType.CoastalScrub:
                            colors[i] = (Color32)Color.Lerp(coastalScrubColor, rockColor, Mathf.Clamp01(y / 6f));
                            break;

                        case Game.Presentation.World.Terrain.BiomeVisualType.RockyHighlandPlateau:
                        case Game.Presentation.World.Terrain.BiomeVisualType.MountainRange:
                            colors[i] = rockColor;
                            break;

                        case Game.Presentation.World.Terrain.BiomeVisualType.AridSandDesert:
                            byte sVar = (byte)Mathf.Clamp(228 + (int)(duneNoise * 8f), 195, 250);
                            colors[i] = new Color32(sVar, (byte)(sVar * 0.86f), (byte)(sVar * 0.62f), 255);
                            break;

                        default: // AlluvialRiverBasin (Upper Nile / Thebes)
                            if (distFromNile < 55f)
                            {
                                colors[i] = siltColor;
                            }
                            else if (distFromNile < 125f)
                            {
                                float t = (distFromNile - 55f) / 70f;
                                colors[i] = (Color32)Color.Lerp(fertileGreen, sandColor, t);
                            }
                            else if (y > 4.5f)
                            {
                                colors[i] = rockColor;
                            }
                            else
                            {
                                byte sandVar = (byte)Mathf.Clamp(228 + (int)(duneNoise * 8f), 195, 250);
                                colors[i] = new Color32(sandVar, (byte)(sandVar * 0.86f), (byte)(sandVar * 0.62f), 255);
                            }
                            break;
                    }
                }
            }

            int triCount = (resX - 1) * (resZ - 1) * 6;
            var triangles = new int[triCount];
            int ti = 0;
            for (int z = 0; z < resZ - 1; z++)
            {
                for (int x = 0; x < resX - 1; x++)
                {
                    int i0 = z * resX + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + resX;
                    int i3 = i2 + 1;

                    triangles[ti++] = i0;
                    triangles[ti++] = i1;
                    triangles[ti++] = i2;

                    triangles[ti++] = i1;
                    triangles[ti++] = i3;
                    triangles[ti++] = i2;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        #region Stylized Bronze Age Production Meshes

        public static Mesh CreateTemplePylonMesh(float width, float height, float depth, Color32 color = default)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(215, 205, 185, 255);
            var mesh = new Mesh { name = "StylizedTemplePylonComplex" };

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            Color32 limestoneColor = color;
            Color32 portalColor = new Color32(185, 160, 130, 255);
            Color32 corniceColor = new Color32(165, 140, 110, 255);
            Color32 goldColor = new Color32(235, 195, 45, 255);

            float pylonWidth = width * 0.38f;
            float gatewayWidth = width * 0.24f;
            float pylonHeight = height;
            float pylonDepth = depth;

            // 1. Left Battered Pylon Tower
            AddBatteredBox(verts, colors, triangles, new Vector3(-width * 0.5f, 0, -pylonDepth * 0.5f), new Vector3(pylonWidth, pylonHeight, pylonDepth), pylonWidth * 0.12f, limestoneColor);
            // Left Cavetto Cornice
            AddBoxVertices(verts, colors, triangles, new Vector3(-width * 0.5f - pylonWidth * 0.05f, pylonHeight, -pylonDepth * 0.5f - pylonDepth * 0.05f), new Vector3(pylonWidth * 1.1f, pylonHeight * 0.08f, pylonDepth * 1.1f), corniceColor);

            // 2. Right Battered Pylon Tower
            AddBatteredBox(verts, colors, triangles, new Vector3(width * 0.5f - pylonWidth, 0, -pylonDepth * 0.5f), new Vector3(pylonWidth, pylonHeight, pylonDepth), pylonWidth * 0.12f, limestoneColor);
            // Right Cavetto Cornice
            AddBoxVertices(verts, colors, triangles, new Vector3(width * 0.5f - pylonWidth - pylonWidth * 0.05f, pylonHeight, -pylonDepth * 0.5f - pylonDepth * 0.05f), new Vector3(pylonWidth * 1.1f, pylonHeight * 0.08f, pylonDepth * 1.1f), corniceColor);

            // 3. Central Monumental Gateway
            float gateHeight = pylonHeight * 0.65f;
            AddBatteredBox(verts, colors, triangles, new Vector3(-gatewayWidth * 0.5f, 0, -pylonDepth * 0.35f), new Vector3(gatewayWidth, gateHeight, pylonDepth * 0.7f), gatewayWidth * 0.08f, portalColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-gatewayWidth * 0.55f, gateHeight, -pylonDepth * 0.4f), new Vector3(gatewayWidth * 1.1f, gateHeight * 0.08f, pylonDepth * 0.8f), corniceColor);

            // 4. Peristyle Hypostyle Columns behind Pylon
            float courtDepth = depth * 1.2f;
            float colRadius = width * 0.04f;
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    float cx = -width * 0.35f + c * (width * 0.35f);
                    float cz = pylonDepth * 0.5f + (r + 1) * (courtDepth * 0.45f);
                    AddBoxVertices(verts, colors, triangles, new Vector3(cx - colRadius, 0, cz - colRadius), new Vector3(colRadius * 2f, pylonHeight * 0.55f, colRadius * 2f), limestoneColor);
                }
            }

            // 5. Front Obelisks
            float obWidth = width * 0.06f;
            float obHeight = pylonHeight * 0.9f;
            float obDist = -pylonDepth * 0.5f - depth * 0.35f;
            AddBatteredBox(verts, colors, triangles, new Vector3(-width * 0.3f - obWidth * 0.5f, 0, obDist), new Vector3(obWidth, obHeight * 0.88f, obWidth), obWidth * 0.2f, corniceColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-width * 0.3f - obWidth * 0.35f, obHeight * 0.88f, obDist + obWidth * 0.15f), new Vector3(obWidth * 0.7f, obHeight * 0.12f, obWidth * 0.7f), goldColor);

            AddBatteredBox(verts, colors, triangles, new Vector3(width * 0.3f - obWidth * 0.5f, 0, obDist), new Vector3(obWidth, obHeight * 0.88f, obWidth), obWidth * 0.2f, corniceColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(width * 0.3f - obWidth * 0.35f, obHeight * 0.88f, obDist + obWidth * 0.15f), new Vector3(obWidth * 0.7f, obHeight * 0.12f, obWidth * 0.7f), goldColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateReedBoatMesh(float length, float width, Color32 color = default)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0) color = new Color32(180, 150, 95, 255);
            var mesh = new Mesh { name = "StylizedReedBoat" };
            float hl = length * 0.5f;
            float hw = width * 0.5f;
            float prowUp = width * 0.8f;

            var verts = new Vector3[]
            {
                // Keel line
                new(-hl, prowUp, 0), new(-hl * 0.5f, 0, 0), new(0, 0, 0), new(hl * 0.5f, 0, 0), new(hl, prowUp, 0),
                // Left gunwale
                new(-hl * 0.7f, prowUp * 0.6f, -hw * 0.5f), new(0, prowUp * 0.5f, -hw), new(hl * 0.7f, prowUp * 0.6f, -hw * 0.5f),
                // Right gunwale
                new(-hl * 0.7f, prowUp * 0.6f, hw * 0.5f), new(0, prowUp * 0.5f, hw), new(hl * 0.7f, prowUp * 0.6f, hw * 0.5f)
            };

            var triangles = new int[]
            {
                // Left hull
                0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4,
                // Right hull
                0, 1, 8, 1, 9, 8, 1, 2, 9, 2, 10, 9, 2, 3, 10, 3, 4, 10
            };

            var colors = new Color32[verts.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = color;

            mesh.vertices = verts;
            mesh.triangles = triangles;
            mesh.colors32 = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreatePalmTreeMesh(float trunkHeight, float crownRadius)
        {
            var mesh = new Mesh { name = "StylizedPalmTree" };
            var trunkColor = new Color32(110, 78, 48, 255);
            var barkRingColor = new Color32(85, 58, 35, 255);
            var frondColor = new Color32(65, 138, 45, 255);
            var frondTipColor = new Color32(115, 172, 60, 255);
            var fruitColor = new Color32(195, 135, 45, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // 1. Curved Trunk with Segmented Rings
            int trunkSegments = 5;
            float segH = trunkHeight / trunkSegments;
            float rBottom = crownRadius * 0.16f;
            float rTop = crownRadius * 0.08f;

            for (int s = 0; s <= trunkSegments; s++)
            {
                float t = (float)s / trunkSegments;
                float r = Mathf.Lerp(rBottom, rTop, t);
                float curveX = Mathf.Sin(t * 1.2f) * (trunkHeight * 0.12f);
                float y = s * segH;
                Color32 col = (s % 2 == 0) ? trunkColor : barkRingColor;

                // 4-sided trunk cross section
                verts.Add(new Vector3(curveX - r, y, -r));
                verts.Add(new Vector3(curveX + r, y, -r));
                verts.Add(new Vector3(curveX + r, y, r));
                verts.Add(new Vector3(curveX - r, y, r));

                for (int k = 0; k < 4; k++) colors.Add(col);

                if (s > 0)
                {
                    int b0 = (s - 1) * 4;
                    int b1 = s * 4;
                    for (int k = 0; k < 4; k++)
                    {
                        int next = (k + 1) % 4;
                        triangles.Add(b0 + k); triangles.Add(b1 + k); triangles.Add(b1 + next);
                        triangles.Add(b0 + k); triangles.Add(b1 + next); triangles.Add(b0 + next);
                    }
                }
            }

            // 2. Date Palm Fruit Clusters under Crown
            float topCurveX = Mathf.Sin(1.2f) * (trunkHeight * 0.12f);
            Vector3 crownBase = new(topCurveX, trunkHeight, 0);
            AddBoxVertices(verts, colors, triangles, crownBase + new Vector3(-0.35f, -0.6f, -0.35f), new Vector3(0.7f, 0.5f, 0.7f), fruitColor);

            // 3. Layered Drooping Palm Fronds (8 radial directions with realistic droop)
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                float nx = Mathf.Cos(angle);
                float nz = Mathf.Sin(angle);

                int baseIdx = verts.Count;
                Vector3 midPoint = crownBase + new Vector3(nx * (crownRadius * 0.55f), 0.35f, nz * (crownRadius * 0.55f));
                Vector3 tipPoint = crownBase + new Vector3(nx * crownRadius, -0.75f, nz * crownRadius);
                Vector3 side1 = crownBase + new Vector3(nx * (crownRadius * 0.5f) + nz * 0.45f, 0.1f, nz * (crownRadius * 0.5f) - nx * 0.45f);

                verts.Add(crownBase);
                verts.Add(midPoint);
                verts.Add(side1);
                verts.Add(tipPoint);

                colors.Add(frondColor);
                colors.Add(frondColor);
                colors.Add(frondColor);
                colors.Add(frondTipColor);

                // Two fan triangles per frond
                triangles.Add(baseIdx); triangles.Add(baseIdx + 1); triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx + 1); triangles.Add(baseIdx + 3); triangles.Add(baseIdx + 2);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateMudbrickDwellingMesh(float width, float height, float depth)
        {
            var mesh = new Mesh { name = "StylizedMudbrickDwelling" };
            var baseColor = new Color32(148, 116, 88, 255);
            var trimColor = new Color32(185, 155, 125, 255);
            var beamColor = new Color32(95, 68, 45, 255);
            var canopyColor = new Color32(175, 145, 85, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            float hw = width * 0.5f;
            float hd = depth * 0.5f;

            // 1. Main Ground Floor with Battered Walls
            AddBatteredBox(verts, colors, triangles, new Vector3(-hw, 0, -hd), new Vector3(width, height * 0.72f, depth), width * 0.05f, baseColor);

            // 2. Projecting wooden ceiling beams (vigas) under roofline
            float beamY = height * 0.68f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw - 0.25f, beamY, -hd * 0.4f), new Vector3(width + 0.5f, 0.2f, 0.2f), beamColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw - 0.25f, beamY, hd * 0.4f), new Vector3(width + 0.5f, 0.2f, 0.2f), beamColor);

            // 3. Rooftop Terrace Parapet
            float roofY = height * 0.72f;
            float pThick = width * 0.08f;
            float pH = height * 0.18f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw + 0.15f, roofY, -hd + 0.15f), new Vector3(width - 0.3f, pH, pThick), trimColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw + 0.15f, roofY, hd - 0.15f - pThick), new Vector3(width - 0.3f, pH, pThick), trimColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw + 0.15f, roofY, -hd + 0.15f), new Vector3(pThick, pH, depth - 0.3f), trimColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hw - 0.15f - pThick, roofY, -hd + 0.15f), new Vector3(pThick, pH, depth - 0.3f), trimColor);

            // 4. Rooftop Malqaf (Slanted Windcatcher facing North)
            float mw = width * 0.32f;
            float md = depth * 0.28f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw + 0.35f, roofY, hd - 0.35f - md), new Vector3(mw, height * 0.32f, md), trimColor);

            // 5. Rooftop Shade Canopy
            AddBoxVertices(verts, colors, triangles, new Vector3(hw - mw - 0.35f, roofY + height * 0.30f, -hd + 0.35f), new Vector3(mw, 0.12f, md * 1.3f), canopyColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hw - mw - 0.35f, roofY, -hd + 0.35f), new Vector3(0.16f, height * 0.30f, 0.16f), beamColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hw - 0.45f, roofY, -hd + 0.35f), new Vector3(0.16f, height * 0.30f, 0.16f), beamColor);

            // 6. External Mudbrick Staircase along side wall
            int steps = 4;
            float stepW = width * 0.18f;
            float stepL = depth * 0.45f / steps;
            for (int s = 0; s < steps; s++)
            {
                float sy = (s + 1) * (roofY / steps);
                AddBoxVertices(verts, colors, triangles, new Vector3(hw - 0.05f, 0, -hd + s * stepL), new Vector3(stepW, sy, stepL), baseColor);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateLevantineAshlarBuildingMesh(float width, float height, float depth)
        {
            var mesh = new Mesh { name = "LevantineAshlarBuilding" };
            var stoneColor = new Color32(205, 192, 175, 255);
            var cedarColor = new Color32(115, 78, 48, 255);
            var roofColor = new Color32(178, 142, 110, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            float hw = width * 0.5f;
            float hd = depth * 0.5f;

            // 1. Two-story dressed ashlar masonry block
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw, 0, -hd), new Vector3(width, height * 0.85f, depth), stoneColor);

            // 2. Heavy Cedar Timber tie-beams between stories
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw - 0.2f, height * 0.45f, -hd - 0.2f), new Vector3(width + 0.4f, 0.25f, depth + 0.4f), cedarColor);

            // 3. Watchtower on corner
            float tw = width * 0.38f;
            float td = depth * 0.38f;
            AddBoxVertices(verts, colors, triangles, new Vector3(hw - tw, height * 0.85f, hd - td), new Vector3(tw, height * 0.45f, td), stoneColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hw - tw - 0.1f, height * 1.30f, hd - td - 0.1f), new Vector3(tw + 0.2f, height * 0.12f, td + 0.2f), cedarColor);

            // 4. Low-pitch terraced clay-stone roof
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw + 0.2f, height * 0.85f, -hd + 0.2f), new Vector3(width - tw - 0.2f, height * 0.15f, depth - 0.4f), roofColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateFurrowedFieldMesh(float width, float length, int rowCount, Color32 cropColor, Color32 soilColor)
        {
            var mesh = new Mesh { name = "FurrowedField" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            float hw = width * 0.5f;
            float hl = length * 0.5f;
            float rowWidth = width / rowCount;

            // 1. Base soil bed with boundary ditch
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw, 0, -hl), new Vector3(width, 0.25f, length), soilColor);

            // 2. Alternating 3D Furrow Ridges and Crop Rows
            float cropH = 0.50f;
            for (int r = 0; r < rowCount; r++)
            {
                float rx = -hw + r * rowWidth + rowWidth * 0.18f;
                float rz = -hl + 0.6f;
                float rlen = length - 1.2f;
                AddBoxVertices(verts, colors, triangles, new Vector3(rx, 0.25f, rz), new Vector3(rowWidth * 0.64f, 0.20f, rlen), soilColor);
                AddBoxVertices(verts, colors, triangles, new Vector3(rx + rowWidth * 0.10f, 0.45f, rz + 0.2f), new Vector3(rowWidth * 0.44f, cropH, rlen - 0.4f), cropColor);
            }

            // 3. Irrigation ditch along boundary
            Color32 ditchWater = new Color32(65, 115, 135, 230);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hw, 0.12f, -hl), new Vector3(width, 0.10f, 1.0f), ditchWater);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateGranaryComplexMesh(float radius, float height, int siloCount = 3)
        {
            var mesh = new Mesh { name = "StylizedGranaryComplex" };
            var siloColor = new Color32(165, 130, 95, 255);
            var capColor = new Color32(140, 105, 75, 255);
            var wallColor = new Color32(145, 112, 82, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Mudbrick courtyard base
            float baseW = radius * 2.2f;
            float baseL = radius * 2.2f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-baseW * 0.5f, 0, -baseL * 0.5f), new Vector3(baseW, 0.4f, baseL), wallColor);

            // Perimeter enclosure wall
            float wH = height * 0.35f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-baseW * 0.5f, 0.4f, -baseL * 0.5f), new Vector3(baseW, wH, 0.35f), wallColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-baseW * 0.5f, 0.4f, baseL * 0.5f - 0.35f), new Vector3(baseW, wH, 0.35f), wallColor);

            float angleStep = 360f / siloCount;
            float siloRadius = radius * 0.45f;
            for (int s = 0; s < siloCount; s++)
            {
                float ang = s * angleStep * Mathf.Deg2Rad;
                float cx = Mathf.Cos(ang) * (radius * 0.55f);
                float cz = Mathf.Sin(ang) * (radius * 0.55f);

                int baseIdx = verts.Count;
                int sides = 6;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * (360f / sides) * Mathf.Deg2Rad;
                    float px = cx + Mathf.Cos(a) * siloRadius;
                    float pz = cz + Mathf.Sin(a) * siloRadius;
                    verts.Add(new Vector3(px, 0.4f, pz));
                    verts.Add(new Vector3(px, height * 0.8f, pz));
                    colors.Add(siloColor);
                    colors.Add(siloColor);
                }

                int apexIdx = verts.Count;
                verts.Add(new Vector3(cx, height, cz));
                colors.Add(capColor);

                for (int i = 0; i < sides; i++)
                {
                    int v0 = baseIdx + i * 2;
                    int v1 = v0 + 1;
                    int v2 = baseIdx + ((i + 1) % sides) * 2;
                    int v3 = v2 + 1;

                    triangles.Add(v0); triangles.Add(v1); triangles.Add(v3);
                    triangles.Add(v0); triangles.Add(v3); triangles.Add(v2);

                    triangles.Add(v1); triangles.Add(apexIdx); triangles.Add(v3);
                }
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateObeliskMesh(float baseWidth, float height)
        {
            var mesh = new Mesh { name = "StylizedObelisk" };
            var shaftColor = new Color32(185, 125, 115, 255); // Red Aswan granite
            var capColor = new Color32(235, 200, 50, 255);    // Electrum/gold pyramidion

            float hw = baseWidth * 0.5f;
            float topW = baseWidth * 0.28f;
            float shaftH = height * 0.88f;

            var verts = new Vector3[]
            {
                // Base
                new(-hw, 0, -hw), new(hw, 0, -hw), new(hw, 0, hw), new(-hw, 0, hw),
                // Shaft top
                new(-topW, shaftH, -topW), new(topW, shaftH, -topW), new(topW, shaftH, topW), new(-topW, shaftH, topW),
                // Pyramidion apex
                new(0, height, 0)
            };

            var colors = new Color32[9];
            for (int i = 0; i < 8; i++) colors[i] = shaftColor;
            colors[8] = capColor;

            var triangles = new int[]
            {
                // Shaft sides
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7,
                // Pyramidion cap
                4, 5, 8,
                5, 6, 8,
                6, 7, 8,
                7, 4, 8
            };

            mesh.vertices = verts;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateWorkshopMesh(string workshopType)
        {
            var mesh = new Mesh { name = $"StylizedWorkshop_{workshopType}" };
            var wallColor = new Color32(155, 125, 95, 255);
            var featureColor = workshopType switch
            {
                "BronzeFoundry" => new Color32(195, 115, 55, 255),
                "PapyrusWorkshop" => new Color32(120, 160, 95, 255),
                "BreweryBakery" => new Color32(200, 165, 80, 255),
                _ => new Color32(170, 110, 80, 255)
            };

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Open courtyard wall
            AddBoxVertices(verts, colors, triangles, new Vector3(-6, 0, -6), new Vector3(12, 2.5f, 1.5f), wallColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-6, 0, 4.5f), new Vector3(12, 2.5f, 1.5f), wallColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-6, 0, -4.5f), new Vector3(1.5f, 2.5f, 9), wallColor);

            // Covered shed / kiln feature in corner
            AddBoxVertices(verts, colors, triangles, new Vector3(0, 0, -4.5f), new Vector3(4.5f, 4f, 4.5f), featureColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateBarracksFortMesh(float radius, float wallHeight)
        {
            var mesh = new Mesh { name = "StylizedBarracksFort" };
            var brickColor = new Color32(145, 115, 85, 255);
            var gateColor = new Color32(110, 80, 50, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            float hr = radius;
            // 4 Corner Bastions
            AddBoxVertices(verts, colors, triangles, new Vector3(-hr, 0, -hr), new Vector3(6, wallHeight + 2f, 6), brickColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hr - 6, 0, -hr), new Vector3(6, wallHeight + 2f, 6), brickColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hr, 0, hr - 6), new Vector3(6, wallHeight + 2f, 6), brickColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hr - 6, 0, hr - 6), new Vector3(6, wallHeight + 2f, 6), brickColor);

            // Curtain walls
            AddBoxVertices(verts, colors, triangles, new Vector3(-hr + 6, 0, -hr), new Vector3(hr * 2 - 12, wallHeight, 3), brickColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hr + 6, 0, hr - 3), new Vector3(hr * 2 - 12, wallHeight, 3), brickColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-hr, 0, -hr + 6), new Vector3(3, wallHeight, hr * 2 - 12), brickColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(hr - 3, 0, -hr + 6), new Vector3(3, wallHeight, hr * 2 - 12), brickColor);

            // Gatehouse portal
            AddBoxVertices(verts, colors, triangles, new Vector3(-3, 0, -hr - 1), new Vector3(6, wallHeight + 1.5f, 5), gateColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateWatchtowerMesh(float baseWidth, float height)
        {
            var mesh = new Mesh { name = "StylizedWatchtower" };
            var towerColor = new Color32(150, 120, 90, 255);
            var roofColor = new Color32(125, 95, 65, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Tapered tower shaft
            AddBoxVertices(verts, colors, triangles, new Vector3(-baseWidth * 0.5f, 0, -baseWidth * 0.5f), new Vector3(baseWidth, height, baseWidth), towerColor);

            // Lookout platform
            float platW = baseWidth * 1.3f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-platW * 0.5f, height, -platW * 0.5f), new Vector3(platW, 1.2f, platW), roofColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateDockQuayMesh(float length, float width)
        {
            var mesh = new Mesh { name = "StylizedDockQuay" };
            var stoneColor = new Color32(190, 180, 160, 255);
            var woodColor = new Color32(120, 85, 50, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Stone wharf platform
            AddBoxVertices(verts, colors, triangles, new Vector3(-length * 0.5f, 0, -width * 0.5f), new Vector3(length, 2f, width), stoneColor);

            // Mooring bollards along waterside edge
            int bollardCount = Math.Max(2, (int)(length / 10f));
            float step = length / (bollardCount + 1);
            for (int b = 1; b <= bollardCount; b++)
            {
                float bx = -length * 0.5f + b * step;
                AddBoxVertices(verts, colors, triangles, new Vector3(bx - 0.4f, 2f, width * 0.5f - 1f), new Vector3(0.8f, 1.2f, 0.8f), woodColor);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateRiverCargoBarqueMesh(float length, float width)
        {
            var mesh = new Mesh { name = "StylizedRiverCargoBarque" };
            var hullColor = new Color32(138, 98, 62, 255);    // Cedar timber hull
            var trimColor = new Color32(185, 135, 75, 255);   // Gold/boxwood trim
            var sailColor = new Color32(236, 230, 215, 255);  // Linen sail
            var cabinColor = new Color32(165, 125, 85, 255);  // Shaded pavilion
            var cargoColor = new Color32(195, 145, 95, 255);  // Amphorae & grain sacks

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            float hl = length * 0.5f;
            float hw = width * 0.5f;

            // 1. Swept Hull (curved upward at prow and stern)
            AddBoxVertices(verts, colors, triangles, new Vector3(-hl * 0.8f, 0, -hw), new Vector3(length * 0.8f, width * 0.55f, width), hullColor);
            // Curved prow
            AddBoxVertices(verts, colors, triangles, new Vector3(hl * 0.4f, width * 0.25f, -hw * 0.8f), new Vector3(length * 0.2f, width * 0.65f, width * 0.8f), trimColor);
            // High stern
            AddBoxVertices(verts, colors, triangles, new Vector3(-hl * 0.6f, width * 0.25f, -hw * 0.8f), new Vector3(length * 0.2f, width * 0.75f, width * 0.8f), trimColor);

            // 2. Central Shaded Passenger/Cargo Pavilion
            AddBoxVertices(verts, colors, triangles, new Vector3(-hl * 0.25f, width * 0.55f, -hw * 0.75f), new Vector3(length * 0.4f, width * 0.75f, width * 0.75f), cabinColor);

            // 3. Cargo Amphorae & Sacks on forward deck
            AddBoxVertices(verts, colors, triangles, new Vector3(hl * 0.18f, width * 0.55f, -hw * 0.6f), new Vector3(length * 0.18f, width * 0.45f, width * 0.6f), cargoColor);

            // 4. Mast & Square Linen Sail
            float mastH = length * 0.85f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.3f, 0, -0.3f), new Vector3(0.6f, mastH, 0.6f), hullColor);

            float sailW = width * 1.9f;
            float sailH = mastH * 0.65f;
            AddBoxVertices(verts, colors, triangles, new Vector3(-sailW * 0.5f, mastH * 0.35f, -0.1f), new Vector3(sailW, sailH, 0.2f), sailColor);

            // 5. Stern Steering Oar (Rudder)
            AddBoxVertices(verts, colors, triangles, new Vector3(-hl * 0.7f, 0, -hw * 0.9f), new Vector3(0.3f, width * 0.9f, width * 0.4f), hullColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateChariotMesh()
        {
            var mesh = new Mesh { name = "StylizedChariot" };
            var woodColor = new Color32(138, 98, 58, 255);
            var bronzeColor = new Color32(195, 125, 52, 255);
            var horseColor = new Color32(165, 105, 65, 255);
            var plumeColor = new Color32(205, 50, 40, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // 1. Chariot Cab (curved wood with bronze railings)
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.2f, 0.4f, -1.0f), new Vector3(2.4f, 1.3f, 1.8f), woodColor);
            // Bronze rail
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.25f, 1.6f, -1.05f), new Vector3(2.5f, 0.15f, 1.9f), bronzeColor);

            // 2. Draft Pole
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.2f, 0.6f, 0.8f), new Vector3(0.4f, 0.3f, 4.2f), woodColor);

            // 3. Spoked Wheels (Left & Right)
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.6f, 0, -0.4f), new Vector3(0.35f, 1.8f, 1.8f), bronzeColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(1.25f, 0, -0.4f), new Vector3(0.35f, 1.8f, 1.8f), bronzeColor);

            // 4. Pair of Galloping Horses (Left & Right of draft pole)
            // Left horse body & head
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.4f, 0.5f, 2.5f), new Vector3(1.0f, 1.6f, 2.8f), horseColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.3f, 1.8f, 4.6f), new Vector3(0.8f, 1.2f, 1.2f), horseColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.2f, 2.8f, 4.8f), new Vector3(0.6f, 0.5f, 0.6f), plumeColor); // Plume

            // Right horse body & head
            AddBoxVertices(verts, colors, triangles, new Vector3(0.4f, 0.5f, 2.5f), new Vector3(1.0f, 1.6f, 2.8f), horseColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(0.5f, 1.8f, 4.6f), new Vector3(0.8f, 1.2f, 1.2f), horseColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(0.6f, 2.8f, 4.8f), new Vector3(0.6f, 0.5f, 0.6f), plumeColor); // Plume

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateInfantryTokenMesh(Color32 uniformColor)
        {
            var mesh = new Mesh { name = "StylizedInfantryToken" };
            var skinColor = new Color32(178, 118, 82, 255);
            var kiltColor = new Color32(235, 230, 218, 255); // White linen schenti
            var shieldColor = new Color32(215, 205, 190, 255); // Cowhide shield
            var shieldSpot = new Color32(45, 35, 30, 255);     // Cowhide spots
            var bronzeColor = new Color32(198, 128, 54, 255);  // Bronze khopesh

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Phalanx unit formation of 4 frontline warriors
            float[] posX = { -0.7f, 0.7f, -0.7f, 0.7f };
            float[] posZ = { 0.4f, 0.4f, -0.5f, -0.5f };

            for (int w = 0; w < 4; w++)
            {
                float x = posX[w];
                float z = posZ[w];

                // Body (torso)
                AddBoxVertices(verts, colors, triangles, new Vector3(x - 0.3f, 0.8f, z - 0.2f), new Vector3(0.6f, 0.9f, 0.4f), skinColor);
                // White linen schenti (kilt)
                AddBoxVertices(verts, colors, triangles, new Vector3(x - 0.32f, 0.3f, z - 0.22f), new Vector3(0.64f, 0.55f, 0.44f), kiltColor);
                // Head
                AddBoxVertices(verts, colors, triangles, new Vector3(x - 0.22f, 1.7f, z - 0.22f), new Vector3(0.44f, 0.48f, 0.44f), skinColor);

                // Ox-hide shield (front warriors)
                if (w < 2)
                {
                    AddBoxVertices(verts, colors, triangles, new Vector3(x - 0.42f, 0.4f, z + 0.25f), new Vector3(0.84f, 1.4f, 0.15f), shieldColor);
                    AddBoxVertices(verts, colors, triangles, new Vector3(x - 0.25f, 0.8f, z + 0.35f), new Vector3(0.4f, 0.5f, 0.1f), shieldSpot);
                }

                // Khopesh curved bronze sword
                AddBoxVertices(verts, colors, triangles, new Vector3(x + 0.35f, 0.8f, z - 0.1f), new Vector3(0.12f, 1.1f, 0.35f), bronzeColor);
            }

            // Royal Standard Banner in center
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.08f, 0, -0.08f), new Vector3(0.16f, 3.6f, 0.16f), bronzeColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.05f, 2.8f, 0.08f), new Vector3(0.1f, 0.7f, 1.1f), uniformColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateArcherTokenMesh(Color32 uniformColor)
        {
            var mesh = new Mesh { name = "StylizedArcherToken" };
            var skinColor = new Color32(175, 115, 80, 255);
            var bowWoodColor = new Color32(115, 80, 45, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Torso
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.6f, 0.8f, -0.4f), new Vector3(1.2f, 1.4f, 0.8f), uniformColor);

            // Head
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.4f, 2.2f, -0.4f), new Vector3(0.8f, 0.8f, 0.8f), skinColor);

            // Composite bow curve
            AddBoxVertices(verts, colors, triangles, new Vector3(0.6f, 0.8f, 0.2f), new Vector3(0.2f, 2.4f, 0.8f), bowWoodColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCanalLockMesh(float width, float depth)
        {
            var mesh = new Mesh { name = "StylizedCanalLock" };
            var stoneColor = new Color32(180, 170, 150, 255);
            var woodGateColor = new Color32(110, 75, 45, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Left retaining bank
            AddBoxVertices(verts, colors, triangles, new Vector3(-width * 0.5f - 2f, 0, -depth * 0.5f), new Vector3(2f, 3.5f, depth), stoneColor);

            // Right retaining bank
            AddBoxVertices(verts, colors, triangles, new Vector3(width * 0.5f, 0, -depth * 0.5f), new Vector3(2f, 3.5f, depth), stoneColor);

            // Sluice gate in center
            AddBoxVertices(verts, colors, triangles, new Vector3(-width * 0.5f, 0, -0.4f), new Vector3(width, 2.8f, 0.8f), woodGateColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateScaffoldingMesh(float width, float height)
        {
            var mesh = new Mesh { name = "StylizedScaffolding" };
            var poleColor = new Color32(145, 110, 70, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Vertical poles
            int poles = Math.Max(2, (int)(width / 4f));
            float step = width / poles;
            for (int p = 0; p <= poles; p++)
            {
                float px = -width * 0.5f + p * step;
                AddBoxVertices(verts, colors, triangles, new Vector3(px - 0.15f, 0, -0.15f), new Vector3(0.3f, height, 0.3f), poleColor);
            }

            // Horizontal crossbeams at intervals
            int tiers = Math.Max(1, (int)(height / 3f));
            float tierStep = height / tiers;
            for (int t = 1; t <= tiers; t++)
            {
                float py = t * tierStep;
                AddBoxVertices(verts, colors, triangles, new Vector3(-width * 0.5f, py - 0.15f, -0.15f), new Vector3(width, 0.3f, 0.3f), poleColor);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateStoneBlockPileMesh()
        {
            var mesh = new Mesh { name = "StylizedStoneBlockPile" };
            var blockColor = new Color32(220, 210, 190, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Tier 1 blocks (3 blocks)
            AddBoxVertices(verts, colors, triangles, new Vector3(-3f, 0, -1.5f), new Vector3(2.8f, 1.4f, 2.8f), blockColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(0.2f, 0, -1.5f), new Vector3(2.8f, 1.4f, 2.8f), blockColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.4f, 0, 1.6f), new Vector3(2.8f, 1.4f, 2.8f), blockColor);

            // Tier 2 blocks on top (2 blocks)
            AddBoxVertices(verts, colors, triangles, new Vector3(-1.5f, 1.4f, -0.5f), new Vector3(2.8f, 1.4f, 2.8f), blockColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateAcaciaScrubMesh()
        {
            var mesh = new Mesh { name = "StylizedAcaciaScrub" };
            var trunkColor = new Color32(110, 80, 50, 255);
            var canopyColor = new Color32(115, 140, 75, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // Slanted trunk
            AddBoxVertices(verts, colors, triangles, new Vector3(-0.3f, 0, -0.3f), new Vector3(0.6f, 3.5f, 0.6f), trunkColor);

            // Flat umbrella canopy disc
            int sides = 8;
            int baseIdx = verts.Count;
            float r = 3.5f;
            float y = 3.2f;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                verts.Add(new Vector3(Mathf.Cos(a) * (r * 0.8f), y + 0.8f, Mathf.Sin(a) * (r * 0.8f)));
                colors.Add(canopyColor);
                colors.Add(canopyColor);
            }

            int topApex = verts.Count;
            verts.Add(new Vector3(0, y + 1.1f, 0));
            colors.Add(canopyColor);

            for (int i = 0; i < sides; i++)
            {
                int v0 = baseIdx + i * 2;
                int v1 = v0 + 1;
                int v2 = baseIdx + ((i + 1) % sides) * 2;
                int v3 = v2 + 1;

                triangles.Add(v0); triangles.Add(v1); triangles.Add(v3);
                triangles.Add(v0); triangles.Add(v3); triangles.Add(v2);

                triangles.Add(v1); triangles.Add(topApex); triangles.Add(v3);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateRiverReedClumpMesh()
        {
            var mesh = new Mesh { name = "StylizedRiverReedClump" };
            var reedColor = new Color32(85, 155, 65, 255);
            var headColor = new Color32(115, 90, 50, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // 5 tall reed stems
            Vector3[] offsets = {
                new(0, 0, 0), new(0.8f, 0, 0.3f), new(-0.6f, 0, 0.5f),
                new(0.4f, 0, -0.6f), new(-0.5f, 0, -0.4f)
            };

            for (int r = 0; r < offsets.Length; r++)
            {
                var o = offsets[r];
                AddBoxVertices(verts, colors, triangles, new Vector3(o.x - 0.08f, 0, o.z - 0.08f), new Vector3(0.16f, 2.8f, 0.16f), reedColor);
                AddBoxVertices(verts, colors, triangles, new Vector3(o.x - 0.15f, 2.6f, o.z - 0.15f), new Vector3(0.3f, 0.7f, 0.3f), headColor);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCrowdActivityMarkerMesh(float radius)
        {
            var mesh = new Mesh { name = "StylizedCrowdActivity" };
            var discColor = new Color32(200, 160, 100, 160);
            var figureColor = new Color32(230, 215, 190, 255);
            var headColor = new Color32(175, 115, 80, 255);

            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            // 1. Central disc (12-sided cylinder)
            int sides = 12;
            int baseIdx = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius));
                verts.Add(new Vector3(Mathf.Cos(a) * radius, 0.25f, Mathf.Sin(a) * radius));
                colors.Add(discColor);
                colors.Add(discColor);
            }
            int topCenter = verts.Count;
            verts.Add(new Vector3(0, 0.25f, 0));
            colors.Add(discColor);

            for (int i = 0; i < sides; i++)
            {
                int v0 = baseIdx + i * 2;
                int v1 = v0 + 1;
                int v2 = baseIdx + ((i + 1) % sides) * 2;
                int v3 = v2 + 1;

                triangles.Add(v0); triangles.Add(v1); triangles.Add(v3);
                triangles.Add(v0); triangles.Add(v3); triangles.Add(v2);

                // Top fan
                triangles.Add(v1); triangles.Add(topCenter); triangles.Add(v3);
            }

            // 2. Representative citizen activity tokens baked directly into the mesh
            float r3 = radius * 0.35f;
            AddBoxVertices(verts, colors, triangles, new Vector3(r3 - 0.6f, 0.25f, -0.6f), new Vector3(1.2f, 2.0f, 1.2f), figureColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(r3 - 0.4f, 2.25f, -0.4f), new Vector3(0.8f, 0.8f, 0.8f), headColor);

            AddBoxVertices(verts, colors, triangles, new Vector3(-r3 - 0.5f, 0.25f, r3 * 0.5f - 0.5f), new Vector3(1.0f, 2.2f, 1.0f), figureColor);
            AddBoxVertices(verts, colors, triangles, new Vector3(-r3 - 0.4f, 2.45f, r3 * 0.5f - 0.4f), new Vector3(0.8f, 0.8f, 0.8f), headColor);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateStylizedFlamePlumeMesh(float height, float radius, Color32 coreColor, Color32 tipColor)
        {
            var mesh = new Mesh { name = "StylizedFlamePlume" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            int sides = 6;
            // 1. Base ring
            int baseStart = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                colors.Add(tipColor);
            }

            // 2. Mid waist (narrowing and lifting)
            int midStart = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = (i * (360f / sides) + 15f) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * radius * 0.75f, height * 0.45f, Mathf.Sin(a) * radius * 0.75f));
                colors.Add(coreColor);
            }

            // 3. Flame tip
            int tipIdx = verts.Count;
            verts.Add(new Vector3(0f, height, 0f));
            colors.Add(tipColor);

            // Triangles for base to mid
            for (int i = 0; i < sides; i++)
            {
                int b0 = baseStart + i;
                int b1 = baseStart + (i + 1) % sides;
                int m0 = midStart + i;
                int m1 = midStart + (i + 1) % sides;

                tris.Add(b0); tris.Add(m0); tris.Add(b1);
                tris.Add(b1); tris.Add(m0); tris.Add(m1);
            }

            // Triangles for mid to tip
            for (int i = 0; i < sides; i++)
            {
                int m0 = midStart + i;
                int m1 = midStart + (i + 1) % sides;

                tris.Add(m0); tris.Add(tipIdx); tris.Add(m1);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateStylizedSmokePuffMesh(float radius, Color32 color)
        {
            var mesh = new Mesh { name = "StylizedSmokePuff" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            int sides = 8;
            // Bottom center
            int bCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, 0f));
            colors.Add(color);

            // Ring 1 (base rim)
            int r1Start = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * radius * 0.6f, radius * 0.3f, Mathf.Sin(a) * radius * 0.6f));
                colors.Add(color);
            }

            // Ring 2 (equator equator bulge)
            int r2Start = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = (i * (360f / sides) + 22.5f) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, radius * 0.9f, Mathf.Sin(a) * radius));
                colors.Add(color);
            }

            // Top cap
            int topIdx = verts.Count;
            verts.Add(new Vector3(0f, radius * 1.8f, 0f));
            colors.Add(color);

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                // Bottom to Ring 1
                tris.Add(bCenter); tris.Add(r1Start + i); tris.Add(r1Start + next);

                // Ring 1 to Ring 2
                tris.Add(r1Start + i); tris.Add(r2Start + i); tris.Add(r1Start + next);
                tris.Add(r1Start + next); tris.Add(r2Start + i); tris.Add(r2Start + next);

                // Ring 2 to Top
                tris.Add(r2Start + i); tris.Add(topIdx); tris.Add(r2Start + next);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateStylizedWaterFrothMesh(float width, float length, Color32 color)
        {
            var mesh = new Mesh { name = "StylizedWaterFroth" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            int segs = 6;
            float step = length / segs;
            float hw = width * 0.5f;

            for (int i = 0; i <= segs; i++)
            {
                float z = i * step - length * 0.5f;
                float taper = 1.0f - Mathf.Abs((float)i / segs - 0.5f) * 0.6f;
                verts.Add(new Vector3(-hw * taper, 0f, z));
                verts.Add(new Vector3(hw * taper, 0f, z));
                colors.Add(color);
                colors.Add(color);
            }

            for (int i = 0; i < segs; i++)
            {
                int v0 = i * 2;
                int v1 = v0 + 1;
                int v2 = (i + 1) * 2;
                int v3 = v2 + 1;

                tris.Add(v0); tris.Add(v2); tris.Add(v1);
                tris.Add(v1); tris.Add(v2); tris.Add(v3);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateSculptedPapyrusColumnMesh(float height, float shaftRadius, float capitalRadius)
        {
            var mesh = new Mesh { name = "StylizedSculptedPapyrusColumn" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            var stoneCol = new Color32(225, 205, 175, 255);
            var capitalCol = new Color32(75, 140, 105, 255); // Papyrus reed green
            var abacusCol = new Color32(210, 190, 160, 255);

            int sides = 8;
            // 1. Stepped Plinth Base (radius * 1.5)
            float plinthR = shaftRadius * 1.45f;
            float plinthH = height * 0.08f;
            int bCenter = verts.Count;
            verts.Add(Vector3.zero);
            colors.Add(stoneCol);
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * plinthR, 0f, Mathf.Sin(a) * plinthR));
                verts.Add(new Vector3(Mathf.Cos(a) * plinthR, plinthH, Mathf.Sin(a) * plinthR));
                colors.Add(stoneCol);
                colors.Add(stoneCol);
            }
            for (int i = 0; i < sides; i++)
            {
                int v0 = bCenter + 1 + i * 2;
                int v1 = v0 + 1;
                int v2 = bCenter + 1 + ((i + 1) % sides) * 2;
                int v3 = v2 + 1;
                tris.Add(v0); tris.Add(v1); tris.Add(v2);
                tris.Add(v2); tris.Add(v1); tris.Add(v3);
            }

            // 2. Fluted Column Shaft with Entasis (from plinthH to height * 0.75)
            float shaftH = height * 0.70f;
            int sBase = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * shaftRadius, plinthH, Mathf.Sin(a) * shaftRadius));
                verts.Add(new Vector3(Mathf.Cos(a) * shaftRadius * 1.10f, plinthH + shaftH * 0.35f, Mathf.Sin(a) * shaftRadius * 1.10f));
                verts.Add(new Vector3(Mathf.Cos(a) * shaftRadius * 0.95f, plinthH + shaftH, Mathf.Sin(a) * shaftRadius * 0.95f));
                colors.Add(stoneCol);
                colors.Add(stoneCol);
                colors.Add(stoneCol);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int b0 = sBase + i * 3; int b1 = b0 + 1; int b2 = b0 + 2;
                int n0 = sBase + next * 3; int n1 = n0 + 1; int n2 = n0 + 2;

                tris.Add(b0); tris.Add(b1); tris.Add(n0);
                tris.Add(n0); tris.Add(b1); tris.Add(n1);

                tris.Add(b1); tris.Add(b2); tris.Add(n1);
                tris.Add(n1); tris.Add(b2); tris.Add(n2);
            }

            // 3. Flaring Papyrus Flower Capital (from plinthH + shaftH to height * 0.92)
            float capBaseY = plinthH + shaftH;
            float capTopY = height * 0.92f;
            int cBase = verts.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (360f / sides) * Mathf.Deg2Rad;
                verts.Add(new Vector3(Mathf.Cos(a) * shaftRadius * 0.95f, capBaseY, Mathf.Sin(a) * shaftRadius * 0.95f));
                verts.Add(new Vector3(Mathf.Cos(a) * capitalRadius, capTopY, Mathf.Sin(a) * capitalRadius));
                colors.Add(capitalCol);
                colors.Add(capitalCol);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int v0 = cBase + i * 2; int v1 = v0 + 1;
                int v2 = cBase + next * 2; int v3 = v2 + 1;
                tris.Add(v0); tris.Add(v1); tris.Add(v2);
                tris.Add(v2); tris.Add(v1); tris.Add(v3);
            }

            // 4. Square Abacus Block at Top
            float abW = capitalRadius * 1.15f;
            AddBoxVertices(verts, colors, tris, new Vector3(-abW * 0.5f, capTopY, -abW * 0.5f), new Vector3(abW, height - capTopY, abW), abacusCol);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateTieredCavettoCorniceMesh(float width, float height, float depth)
        {
            var mesh = new Mesh { name = "StylizedCavettoCornice" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            var torusCol = new Color32(215, 175, 95, 255); // Golden roll
            var blueCol = new Color32(45, 95, 145, 255);   // Egyptian blue fluting
            var goldCol = new Color32(235, 195, 75, 255);   // Gold reed tips

            // 1. Torus Molding (cylindrical roll along base)
            AddBoxVertices(verts, colors, tris, new Vector3(-width * 0.52f, 0f, -depth * 0.52f), new Vector3(width * 1.04f, height * 0.20f, depth * 1.04f), torusCol);

            // 2. Flaring Cavetto Inward-to-Outward Curve
            AddBatteredBox(verts, colors, tris, 
                new Vector3(-width * 0.50f, height * 0.20f, -depth * 0.50f),
                new Vector3(width, height * 0.70f, depth),
                -width * 0.08f, blueCol);

            // 3. Top Horizontal Lip
            AddBoxVertices(verts, colors, tris, new Vector3(-width * 0.58f, height * 0.90f, -depth * 0.58f), new Vector3(width * 1.16f, height * 0.10f, depth * 1.16f), goldCol);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateTerracottaAmphoraClusterMesh()
        {
            var mesh = new Mesh { name = "StylizedTerracottaAmphoraCluster" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            var clayCol = new Color32(195, 95, 65, 255);
            var standCol = new Color32(115, 80, 50, 255);
            var stopperCol = new Color32(210, 195, 160, 255);

            // Wooden ring stand
            AddBoxVertices(verts, colors, tris, new Vector3(-1.2f, 0f, -1.2f), new Vector3(2.4f, 0.35f, 2.4f), standCol);

            // 4 amphorae arranged in cluster
            Vector3[] offsets = new Vector3[]
            {
                new Vector3(-0.45f, 0.20f, -0.45f),
                new Vector3(0.45f, 0.20f, -0.45f),
                new Vector3(-0.45f, 0.20f, 0.45f),
                new Vector3(0.45f, 0.20f, 0.45f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 o = offsets[i];
                // Tapered body
                AddBatteredBox(verts, colors, tris, new Vector3(o.x - 0.25f, o.y, o.z - 0.25f), new Vector3(0.50f, 0.90f, 0.50f), -0.06f, clayCol);
                // Neck
                AddBoxVertices(verts, colors, tris, new Vector3(o.x - 0.12f, o.y + 0.90f, o.z - 0.12f), new Vector3(0.24f, 0.35f, 0.24f), clayCol);
                // Clay Stopper
                AddBoxVertices(verts, colors, tris, new Vector3(o.x - 0.08f, o.y + 1.25f, o.z - 0.08f), new Vector3(0.16f, 0.12f, 0.16f), stopperCol);
                // Two handles
                AddBoxVertices(verts, colors, tris, new Vector3(o.x - 0.32f, o.y + 0.70f, o.z - 0.05f), new Vector3(0.08f, 0.30f, 0.10f), clayCol);
                AddBoxVertices(verts, colors, tris, new Vector3(o.x + 0.24f, o.y + 0.70f, o.z - 0.05f), new Vector3(0.08f, 0.30f, 0.10f), clayCol);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateWovenWickerBasketsMesh()
        {
            var mesh = new Mesh { name = "StylizedWovenWickerBaskets" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            var reedCol = new Color32(185, 150, 95, 255);
            var grainCol = new Color32(225, 195, 115, 255);
            var dateCol = new Color32(85, 45, 30, 255);
            var figCol = new Color32(115, 65, 95, 255);

            // Basket 1: Grain (center)
            AddBatteredBox(verts, colors, tris, new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.8f, 0.65f, 0.8f), -0.08f, reedCol);
            AddBoxVertices(verts, colors, tris, new Vector3(-0.35f, 0.55f, -0.35f), new Vector3(0.7f, 0.12f, 0.7f), grainCol);

            // Basket 2: Dried Dates (left)
            AddBatteredBox(verts, colors, tris, new Vector3(-1.2f, 0f, -0.3f), new Vector3(0.65f, 0.55f, 0.65f), -0.06f, reedCol);
            AddBoxVertices(verts, colors, tris, new Vector3(-1.15f, 0.45f, -0.25f), new Vector3(0.55f, 0.12f, 0.55f), dateCol);

            // Basket 3: Figs (right)
            AddBatteredBox(verts, colors, tris, new Vector3(0.55f, 0f, -0.3f), new Vector3(0.65f, 0.55f, 0.65f), -0.06f, reedCol);
            AddBoxVertices(verts, colors, tris, new Vector3(0.60f, 0.45f, -0.25f), new Vector3(0.55f, 0.12f, 0.55f), figCol);

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateOxhideCopperIngotStackMesh()
        {
            var mesh = new Mesh { name = "StylizedOxhideCopperIngots" };
            var verts = new List<Vector3>();
            var colors = new List<Color32>();
            var tris = new List<int>();

            var copperCol = new Color32(185, 85, 45, 255);
            var timberCol = new Color32(115, 75, 45, 255);

            // Dunnage timber skids underneath
            AddBoxVertices(verts, colors, tris, new Vector3(-0.9f, 0f, -0.5f), new Vector3(1.8f, 0.15f, 0.25f), timberCol);
            AddBoxVertices(verts, colors, tris, new Vector3(-0.9f, 0f, 0.25f), new Vector3(1.8f, 0.15f, 0.25f), timberCol);

            // 3 stacked oxhide ingots with 4 corner ear handles
            for (int i = 0; i < 3; i++)
            {
                float y = 0.15f + i * 0.14f;
                // Central plate
                AddBoxVertices(verts, colors, tris, new Vector3(-0.70f, y, -0.40f), new Vector3(1.40f, 0.12f, 0.80f), copperCol);
                // 4 flared ear handles
                AddBoxVertices(verts, colors, tris, new Vector3(-0.85f, y, -0.48f), new Vector3(0.20f, 0.12f, 0.20f), copperCol);
                AddBoxVertices(verts, colors, tris, new Vector3(0.65f, y, -0.48f), new Vector3(0.20f, 0.12f, 0.20f), copperCol);
                AddBoxVertices(verts, colors, tris, new Vector3(-0.85f, y, 0.28f), new Vector3(0.20f, 0.12f, 0.20f), copperCol);
                AddBoxVertices(verts, colors, tris, new Vector3(0.65f, y, 0.28f), new Vector3(0.20f, 0.12f, 0.20f), copperCol);
            }

            mesh.vertices = verts.ToArray();
            mesh.colors32 = colors.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddBoxVertices(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 pos, Vector3 size, Color32 color)
        {
            int baseIdx = verts.Count;
            float x0 = pos.x; float x1 = pos.x + size.x;
            float y0 = pos.y; float y1 = pos.y + size.y;
            float z0 = pos.z; float z1 = pos.z + size.z;

            // 8 corners
            verts.Add(new Vector3(x0, y0, z0)); // 0
            verts.Add(new Vector3(x1, y0, z0)); // 1
            verts.Add(new Vector3(x1, y1, z0)); // 2
            verts.Add(new Vector3(x0, y1, z0)); // 3
            verts.Add(new Vector3(x0, y0, z1)); // 4
            verts.Add(new Vector3(x1, y0, z1)); // 5
            verts.Add(new Vector3(x1, y1, z1)); // 6
            verts.Add(new Vector3(x0, y1, z1)); // 7

            for (int i = 0; i < 8; i++) colors.Add(color);

            int[] bTris = {
                // Front
                baseIdx + 0, baseIdx + 2, baseIdx + 1, baseIdx + 0, baseIdx + 3, baseIdx + 2,
                // Back
                baseIdx + 5, baseIdx + 7, baseIdx + 4, baseIdx + 5, baseIdx + 6, baseIdx + 7,
                // Top
                baseIdx + 3, baseIdx + 6, baseIdx + 2, baseIdx + 3, baseIdx + 7, baseIdx + 6,
                // Bottom
                baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 0, baseIdx + 5, baseIdx + 4,
                // Left
                baseIdx + 4, baseIdx + 3, baseIdx + 0, baseIdx + 4, baseIdx + 7, baseIdx + 3,
                // Right
                baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 1, baseIdx + 6, baseIdx + 5
            };
            tris.AddRange(bTris);
        }

        private static void AddBatteredBox(List<Vector3> verts, List<Color32> colors, List<int> tris, Vector3 pos, Vector3 size, float inset, Color32 color)
        {
            int baseIdx = verts.Count;
            float x0 = pos.x; float x1 = pos.x + size.x;
            float y0 = pos.y; float y1 = pos.y + size.y;
            float z0 = pos.z; float z1 = pos.z + size.z;

            // Bottom 4 vertices
            verts.Add(new Vector3(x0, y0, z0)); // 0
            verts.Add(new Vector3(x1, y0, z0)); // 1
            verts.Add(new Vector3(x1, y0, z1)); // 2
            verts.Add(new Vector3(x0, y0, z1)); // 3

            // Top 4 vertices (battered / inward-sloping)
            verts.Add(new Vector3(x0 + inset, y1, z0 + inset)); // 4
            verts.Add(new Vector3(x1 - inset, y1, z0 + inset)); // 5
            verts.Add(new Vector3(x1 - inset, y1, z1 - inset)); // 6
            verts.Add(new Vector3(x0 + inset, y1, z1 - inset)); // 7

            for (int i = 0; i < 8; i++) colors.Add(color);

            int[] bTris = {
                // Bottom
                baseIdx + 0, baseIdx + 2, baseIdx + 1, baseIdx + 0, baseIdx + 3, baseIdx + 2,
                // Top
                baseIdx + 4, baseIdx + 5, baseIdx + 6, baseIdx + 4, baseIdx + 6, baseIdx + 7,
                // Front
                baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 0, baseIdx + 5, baseIdx + 4,
                // Back
                baseIdx + 2, baseIdx + 3, baseIdx + 7, baseIdx + 2, baseIdx + 7, baseIdx + 6,
                // Left
                baseIdx + 3, baseIdx + 0, baseIdx + 4, baseIdx + 3, baseIdx + 4, baseIdx + 7,
                // Right
                baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 1, baseIdx + 6, baseIdx + 5
            };
            tris.AddRange(bTris);
        }

        #endregion
    }
}
