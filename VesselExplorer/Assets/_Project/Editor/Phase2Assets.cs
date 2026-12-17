using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VesselExplorer.Core;
using VesselExplorer.Gameplay;
using VesselExplorer.Medical;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Procedural low-poly medical assets (assets.md §2: 血管/内皮/红细胞/LDL/斑块
    /// 全部程序化自制,独立建模、独立 Prefab)。External models may later replace
    /// the meshes without touching interaction or data layers.
    /// </summary>
    public static class Phase2Assets
    {
        public const float VesselLength = 60f;
        public const float VesselRadius = 2.7f; // 12-11 用户反馈「通道粗一些」: 2.2 → 2.7

        const string k_ModelsRoot = "Assets/_Project/Art/Models";
        const string k_TexturesRoot = "Assets/_Project/Art/Textures";
        const string k_MaterialsRoot = "Assets/_Project/Art/Materials";
        const string k_PrefabsRoot = "Assets/_Project/Prefabs";

        // ---------------------------------------------------------------- meshes

        public static Mesh BuildShellMesh(float length, float radius, int radialSegments, int rings,
            Func<float, float, float> radiusMod, bool inward, bool sealEnds = false)
        {
            int sideCount = (radialSegments + 1) * (rings + 1);
            int capCount = 2 * radialSegments + 1;
            var verts = new Vector3[sideCount + (sealEnds ? capCount * 2 : 0)];
            var uvs = new Vector2[verts.Length];
            var vi = 0;
            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float z = t * length;
                for (int s = 0; s <= radialSegments; s++)
                {
                    // Coincident positions on the UV wrap, including the two end rings.
                    float a = s == radialSegments ? 0f : s / (float)radialSegments * Mathf.PI * 2f;
                    float r = radiusMod(t, a) * radius;
                    verts[vi] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
                    uvs[vi] = new Vector2(s / (float)radialSegments, t);
                    vi++;
                }
            }

            var tris = new List<int>();
            for (int ring = 0; ring < rings; ring++)
                for (int s = 0; s < radialSegments; s++)
                {
                    int a = ring * (radialSegments + 1) + s;
                    int b = a + radialSegments + 1;
                    int c = b + 1;
                    int d = a + 1;
                    if (!inward) tris.AddRange(new[] { a, b, c, a, c, d });
                    else tris.AddRange(new[] { a, c, b, a, d, c });
                }

            if (sealEnds)
            {
                AddCap(0, 1f, inward);
                AddCap(rings * (radialSegments + 1), -1f, !inward);
            }

            void AddCap(int rim, float direction, bool reverse)
            {
                // Copy the actual tapered/irregular rim. Separate UVs avoid a pinched
                // texture at the centre and keep the cap normals off the side wall.
                int edge = vi, fold = vi + radialSegments, centre = fold + radialSegments;
                float z = verts[rim].z;
                for (int s = 0; s < radialSegments; ++s)
                {
                    var v = verts[rim + s];
                    verts[edge + s] = v;
                    verts[fold + s] = new Vector3(v.x * 0.72f, v.y * 0.72f, z + direction * radius * 0.05f);
                    int t = (s + 1) % radialSegments;
                    Face(edge + s, edge + t, fold + s);
                    Face(edge + t, fold + t, fold + s);
                    Face(fold + s, fold + t, centre);
                }
                verts[centre] = new Vector3(0f, 0f, z);
                for (; vi <= centre; ++vi)
                    uvs[vi] = new Vector2(0.5f + verts[vi].x / (6f * radius), 0.5f + verts[vi].y / (9f * radius));

                void Face(int a, int b, int c)
                {
                    tris.Add(a);
                    tris.Add(reverse ? c : b);
                    tris.Add(reverse ? b : c);
                }
            }

            var mesh = new Mesh { vertices = verts, triangles = tris.ToArray(), uv = uvs };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Biconcave disc (RBC), plane in XY, thickness along Z. Center thin, rim thick.</summary>
        public static Mesh BuildBiconcaveDisc(int segments = 16, float radius = 1f)
        {
            if (segments < 3) throw new ArgumentOutOfRangeException(nameof(segments));
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            // Keep the maximum thickness inside the rim so the sides roll over.
            float[] rings = { 0.48f, 0.81f, 1f };
            float[] heights = { 0.24f, 0.40f, 0.12f };
            int stride = 1 + rings.Length * segments;
            var verts = new List<Vector3>(2 * stride);
            var uvs = new List<Vector2>(2 * stride);
            var tris = new List<int>(12 * segments * rings.Length);

            // One center vertex per side, followed by the concentric rings.
            for (int side = 0; side < 2; side++)
            {
                int center = side * stride;
                float sign = side == 0 ? -1f : 1f;
                verts.Add(new Vector3(0f, 0f, sign * 0.105f * radius));
                uvs.Add(new Vector2(0f, 0f));
                for (int row = 0; row < rings.Length; row++)
                {
                    float rn = rings[row];
                    for (int j = 0; j < segments; j++)
                    {
                        float a = j * Mathf.PI * 2f / segments;
                        float r = rn * radius;
                        verts.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, sign * heights[row] * radius));
                        uvs.Add(new Vector2(rn, j / (float)segments));
                    }
                }

                void Face(int a, int b, int c)
                {
                    tris.Add(a);
                    tris.Add(side == 1 ? b : c);
                    tris.Add(side == 1 ? c : b);
                }

                for (int j = 0; j < segments; j++)
                {
                    int a = center + 1 + j;
                    int b = center + 1 + (j + 1) % segments;
                    Face(center, a, b);
                    for (int ring = 1; ring < rings.Length; ring++)
                    {
                        int c = b + segments, d = a + segments;
                        Face(a, c, b);
                        Face(a, d, c);
                        a = d;
                        b = c;
                    }
                }
            }

            int bottomOuter = stride - segments;
            for (int j = 0; j < segments; j++)
            {
                int a = bottomOuter + j;
                int b = bottomOuter + (j + 1) % segments;
                tris.AddRange(new[] { a, b, b + stride, a, b + stride, a + stride });
            }

            var mesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray(), uv = uvs.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        [MenuItem("Vessel Explorer/Medical/Rebuild RBC Mesh Only")]
        static void RebuildRbcMeshOnly()
        {
            var path = $"{k_ModelsRoot}/Cells/rbc_disc.mesh";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) throw new FileNotFoundException("Missing RBC mesh", path);
            var disc = BuildBiconcaveDisc();
            try
            {
                Undo.RegisterCompleteObjectUndo(existing, "Rebuild RBC Mesh");
                EditorUtility.CopySerialized(disc, existing);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
            }
            finally { UnityEngine.Object.DestroyImmediate(disc); }
        }

        /// <summary>Deterministic lumpy sphere (plaque / LDL).</summary>
        public static Mesh BuildLumpySphere(int latSeg, int lonSeg, float radius, float lump, float seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int i = 0; i <= latSeg; i++)
            {
                float theta = i / (float)latSeg * Mathf.PI;
                for (int j = 0; j <= lonSeg; j++)
                {
                    float phi = j / (float)lonSeg * Mathf.PI * 2f;
                    var dir = new Vector3(
                        Mathf.Sin(theta) * Mathf.Cos(phi),
                        Mathf.Cos(theta),
                        Mathf.Sin(theta) * Mathf.Sin(phi));
                    float n = Mathf.Sin(dir.x * 3.7f + seed) * Mathf.Cos(dir.y * 3.1f - seed * 0.7f)
                              * Mathf.Sin(dir.z * 2.6f + seed * 1.3f);
                    verts.Add(dir * radius * (1f + lump * n));
                    uvs.Add(new Vector2(j / (float)lonSeg, i / (float)latSeg));
                }
            }

            var tris = new List<int>();
            for (int i = 0; i < latSeg; i++)
                for (int j = 0; j < lonSeg; j++)
                {
                    int a = i * (lonSeg + 1) + j;
                    int b = a + lonSeg + 1;
                    int c = b + 1;
                    int d = a + 1;
                    tris.AddRange(new[] { a, b, c, a, c, d });
                }

            var mesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray(), uv = uvs.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------- assets (idempotent)

        // Organic vessel modulation: gentle breathing along the length +
        // longitudinal smooth-muscle ridges that slowly spiral (真实感: 管壁不再是直圆筒).
        static float VesselRadiusMod(float t, float angle)
        {
            var breathing = 0.045f * Mathf.Sin(t * Mathf.PI * 2f) * Mathf.Sin(t * Mathf.PI * 3f);
            var ridges = 0.025f * Mathf.Cos(7f * angle + t * 4.5f);
            var taper = 1f - 0.10f * t * t; // slightly narrower toward the far end
            return (1f + breathing + ridges) * taper;
        }

        public static void EnsureMeshesAndTextures()
        {
            SaveMesh($"{k_ModelsRoot}/Vessel/vessel_wall.mesh", BuildShellMesh(
                VesselLength, VesselRadius, 32, 72, VesselRadiusMod, false));
            SaveMesh($"{k_ModelsRoot}/Vessel/vessel_wall_inner.mesh", BuildShellMesh(
                VesselLength, VesselRadius - 0.12f, 32, 72, VesselRadiusMod, true, sealEnds: true));

            SaveMesh($"{k_ModelsRoot}/Cells/rbc_disc.mesh", BuildBiconcaveDisc());
            SaveMesh($"{k_ModelsRoot}/Molecules/ldl_particle.mesh", BuildLumpySphere(10, 14, 0.5f, 0.08f, 3.1f));
            SaveMesh($"{k_ModelsRoot}/Molecules/pcsk9.mesh", BuildLumpySphere(8, 12, 1f, 0.22f, 12.3f));
            SaveMesh($"{k_ModelsRoot}/Cells/macrophage.mesh", BuildLumpySphere(10, 14, 1f, 0.45f, 21.7f));
            SaveMesh($"{k_ModelsRoot}/Plaque/plaque_blob.mesh", BuildLumpySphere(10, 14, 1f, 0.35f, 7.7f));
            SaveTexture($"{k_TexturesRoot}/endothelium_cells.png", BuildEndotheliumTexture());
        }

        static void SaveMesh(string path, Mesh mesh)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // Replace contents so rebuilds pick up generator changes.
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return;
            }
            AssetDatabase.CreateAsset(mesh, path);
        }

        static void SaveTexture(string path, Texture2D texture)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static Texture2D BuildEndotheliumTexture()
        {
            const int size = EndotheliumTexture.Size;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            tex.LoadRawTextureData(EndotheliumTexture.Bake());
            tex.Apply();
            return tex;
        }

        public static void EnsureWssShader()
        {
            const string path = "Assets/_Project/Art/Shaders/VesselWss.shader";
            // Keep the checked-in shader as the single source during a full rebuild.
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidDataException("Cannot import " + path);
        }

        public static void EnsureMaterials()
        {
            Directory.CreateDirectory(k_MaterialsRoot);
            var vessel = CreateMaterial("VesselWall", "#7A2E2E", 0.45f);
            vessel.SetInt("_Cull", (int)CullMode.Off); // visible from inside & outside

            const string liningTint = "#B43C4B";
            var endo = CreateMaterial("Endothelium", liningTint, 0.3f);
            // Phase 4: WSS heat map reads vertex colors through the custom shader.
            var wssShader = Shader.Find("Custom/VesselWss");
            if (wssShader != null)
            {
                endo.shader = wssShader;
                endo.SetColor("_BaseColor", ParseHex(liningTint));
            }
            var cellTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_TexturesRoot}/endothelium_cells.png");
            if (cellTex != null)
            {
                endo.SetTexture("_BaseMap", cellTex);
                endo.SetTextureScale("_BaseMap", new Vector2(6f, 9f));
                EditorUtility.SetDirty(endo);
            }

            CreateMaterial("RedBloodCell", "#B52227", 0.25f);
            CreateMaterial("LDLParticle", "#E8B84A", 0.5f);
            ConfigurePlaqueMaterial("Plaque", "#E5AB93", 0.33f);
            ConfigurePlaqueMaterial("PlaqueLipid", "#EEA633", 0.42f);
            ConfigurePlaqueMaterial("PlaqueCalcium", "#FFF1CE", 0.16f);
            CreateMaterial("PCSK9", "#3FA796", 0.45f);
            CreateMaterial("Macrophage", "#9C7BB5", 0.3f);
            CreateMaterial("FoamCell", "#B7A16C", 0.3f);
            CreateMaterial("Turbulence", "#8A2F2F", 0.1f);
            var portal = CreateMaterial("ArteryPortal", "#19B5C8", 0.6f);
            portal.EnableKeyword("_EMISSION");
            portal.SetColor("_EmissionColor", new Color(0.1f, 0.55f, 0.65f) * 1.6f);

            // P1-1 知识图谱: 掌握=青蓝发光 / 未掌握=暗灰; 边=暗/亮两档(Particles/Unlit 适配 LineRenderer)。
            var nodeLit = CreateMaterial("KnowledgeNodeLit", "#4FC3F7", 0.5f);
            nodeLit.EnableKeyword("_EMISSION");
            nodeLit.SetColor("_EmissionColor", new Color(0.12f, 0.35f, 0.45f) * 1.5f);
            CreateMaterial("KnowledgeNodeDim", "#3C4650", 0.2f);
            EnsureMaterialAsset("KnowledgeEdge",
                new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { color = ParseHex("#4A5A70") });
            EnsureMaterialAsset("KnowledgeEdgeLit",
                new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { color = ParseHex("#4FC3F7") });
            AssetDatabase.SaveAssets();
        }

        static void ConfigurePlaqueMaterial(string name, string color, float smoothness)
        {
            var mat = CreateMaterial(name, color, smoothness);
            mat.color = ParseHex(color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);
        }

        static Material EnsureMaterialAsset(string name, Material mat)
        {
            var path = $"{k_MaterialsRoot}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material CreateMaterial(string name, string hex, float smoothness)
        {
            var path = $"{k_MaterialsRoot}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader) { color = ParseHex(hex) };
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Color ParseHex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // -------------------------------------------------------------- prefabs

        public static void EnsurePrefabs()
        {
            var vesselMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{k_ModelsRoot}/Vessel/vessel_wall.mesh");
            var rbcMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{k_ModelsRoot}/Cells/rbc_disc.mesh");
            var ldlMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{k_ModelsRoot}/Molecules/ldl_particle.mesh");
            var plaqueMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{k_ModelsRoot}/Plaque/plaque_section.mesh");
            if (plaqueMesh == null || plaqueMesh.subMeshCount != 3)
                throw new InvalidDataException("Rebuild plaque with tools/bake_plaque.py.");

            SavePrefab($"{k_PrefabsRoot}/Vessel/VesselWall.prefab",
                BuildMeshObject("VesselWall", vesselMesh, "VesselWall", null));
            SavePrefab($"{k_PrefabsRoot}/BloodCells/RedBloodCell.prefab",
                BuildMeshObject("RedBloodCell", rbcMesh, "RedBloodCell", "red_blood_cell"));
            SavePrefab($"{k_PrefabsRoot}/Molecules/LDLParticle.prefab",
                BuildMeshObject("LDLParticle", ldlMesh, "LDLParticle", "ldl_particle"));
            var plaque = BuildMeshObject("Plaque", plaqueMesh, null, "plaque");
            plaque.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/Plaque.mat"),
                AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/PlaqueLipid.mat"),
                AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/PlaqueCalcium.mat")
            };
            var plaqueCollider = plaque.GetComponent<SphereCollider>();
            plaqueCollider.center = new Vector3(0f, -0.12f, 0f);
            plaqueCollider.radius = 1.16f;
            SavePrefab($"{k_PrefabsRoot}/Plaque/Plaque.prefab", plaque);

            var macroMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{k_ModelsRoot}/Cells/macrophage.mesh");

            // Bake the four material groups explicitly to avoid OBJ importer merging.
            var realPcsk9 = AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/_Project/Art/Models/Imported/PCSK9/pcsk9_cpk.mesh");
            if (realPcsk9 == null || realPcsk9.subMeshCount != 4)
                throw new InvalidDataException("Rebuild C/N/O/S submeshes with tools/bake_pcsk9.py.");
            var pcsk9 = BuildMeshObject("PCSK9", realPcsk9, null, "pcsk9");
            {
                // Match the explicit C/N/O/S order in bake_pcsk9.py.
                var folder = "Assets/_Project/Art/Models/Imported/PCSK9";
                var cpkColors = new[]
                {
                    new Color(0.55f, 0.55f, 0.55f), // C
                    new Color(0.20f, 0.35f, 0.90f), // N
                    new Color(0.90f, 0.20f, 0.15f), // O
                    new Color(0.95f, 0.85f, 0.20f), // S
                };
                var elements = new[] { "C", "N", "O", "S" };
                var rend = pcsk9.GetComponent<Renderer>();
                var mats = new Material[cpkColors.Length];
                uint triangles = 0;
                for (int i = 0; i < cpkColors.Length; i++)
                {
                    var path = $"{folder}/cpk_{elements[i]}.mat";
                    var cpkMat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (cpkMat == null)
                    {
                        cpkMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = cpkColors[i] };
                        AssetDatabase.CreateAsset(cpkMat, path);
                    }
                    cpkMat.EnableKeyword("_EMISSION");
                    cpkMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    EditorUtility.SetDirty(cpkMat);
                    triangles += realPcsk9.GetIndexCount(i) / 3;
                    mats[i] = cpkMat;
                }
                rend.sharedMaterials = mats;
                AssetDatabase.SaveAssets();

                // 归一化: 最大边 0.6m(原子坐标单位是 Å), 碰撞体随真实包围盒适配。
                var b = realPcsk9.bounds;
                var maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                var s = maxDim > 0f ? 0.6f / maxDim : 0.5f;
                pcsk9.transform.localScale = Vector3.one * s;
                var col = pcsk9.GetComponent<SphereCollider>();
                if (col != null) col.radius = maxDim * 0.55f; // world ≈ 0.33 m
                Debug.Log($"[Phase2] PCSK9 using real structure 2P4E: {triangles} tris, scale {s:F4}, submeshes {realPcsk9.subMeshCount}");
            }
            SavePrefab($"{k_PrefabsRoot}/Molecules/PCSK9.prefab", pcsk9);
            SavePrefab($"{k_PrefabsRoot}/Cells/Macrophage.prefab",
                BuildMeshObject("Macrophage", macroMesh, "Macrophage", "macrophage"));

            // Foam cell = macrophage blob + visible lipid droplets (转变可视化).
            var foam = BuildMeshObject("FoamCell", macroMesh, "FoamCell", "foam_cell");
            var droplets = new GameObject("LipidDroplets");
            droplets.transform.SetParent(foam.transform, false);
            for (int i = 0; i < 6; i++)
            {
                var a = i / 6f * Mathf.PI * 2f;
                var d = new GameObject($"Droplet_{i}");
                d.transform.SetParent(droplets.transform, false);
                d.AddComponent<MeshFilter>().sharedMesh = ldlMesh;
                d.AddComponent<MeshRenderer>().sharedMaterial =
                    AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/LDLParticle.mat");
                d.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.62f, Mathf.Sin(a) * 0.62f,
                    ((i % 2) - 0.5f) * 0.5f);
                d.transform.localScale = Vector3.one * 0.45f;
            }
            SavePrefab($"{k_PrefabsRoot}/Cells/FoamCell.prefab", foam);

            // AI 导师 NPC (demo.md 场景4): 悬浮胶囊 + 发光眼。
            var npc = new GameObject("TutorNPC");
            var bodyP = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyP.transform.SetParent(npc.transform, false);
            bodyP.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            bodyP.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/VesselWall.mat");
            var eyeP = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeP.transform.SetParent(npc.transform, false);
            eyeP.transform.localPosition = new Vector3(0f, 0.55f, -0.24f);
            eyeP.transform.localScale = Vector3.one * 0.16f;
            eyeP.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/ArteryPortal.mat");
            npc.AddComponent<TutorHover>();
            SavePrefab($"{k_PrefabsRoot}/NPC/TutorNPC.prefab", npc);
        }

        static GameObject BuildMeshObject(string name, Mesh mesh, string materialName, string entityId)
        {
            var go = new GameObject(name);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (materialName != null)
                mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/{materialName}.mat");

            if (entityId != null)
            {
                go.AddComponent<MedicalObject>().SetEntityId(entityId);
                go.AddComponent<SphereCollider>();
            }
            return go;
        }

        static void SavePrefab(string path, GameObject go)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------- P0 打磨: UI/后期/音频

        /// <summary>白色圆角矩形 sprite(9-slice 边框由 TextureImporter.spriteBorder 定义)。</summary>
        public static void EnsureUISprites()
        {
            Directory.CreateDirectory("Assets/_Project/Art/UI");
            SaveSprite("Assets/_Project/Art/UI/ui_panel.png",
                BuildRoundedRectTexture(128, 30f), new Vector4(30, 30, 30, 30));
            SaveSprite("Assets/_Project/Art/UI/ui_button.png",
                BuildRoundedRectTexture(96, 22f), new Vector4(22, 22, 22, 22));
        }

        static Texture2D BuildRoundedRectTexture(int size, float radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var half = new Vector2(size * 0.5f - 1f, size * 0.5f - 1f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Rounded-box SDF, 1.5px 抗锯齿软边。
                    var p = new Vector2(x - size * 0.5f + 0.5f, y - size * 0.5f + 0.5f);
                    var q = new Vector2(Mathf.Abs(p.x) - (half.x - radius), Mathf.Abs(p.y) - (half.y - radius));
                    var sdf = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                              + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.75f - sdf);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();
            return tex;
        }

        static void SaveSprite(string path, Texture2D texture, Vector4 border)
        {
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path); // 首次落盘先导入, 否则 importer 查不到
            var importer = (TextureImporter)AssetImporter.GetAtPath(path)
                           ?? throw new InvalidOperationException("TextureImporter missing: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; // 世界空间 UI 固定缩放, 省 VR 内存
            importer.SaveAndReimport();
        }

        /// <summary>全局后处理 Profile: Bloom + ACES + Vignette + 轻度调色(移动端保守参数)。</summary>
        public static void EnsurePostProcessProfile()
        {
            Directory.CreateDirectory("Assets/_Project/Art/PostProcessing");
            const string path = "Assets/_Project/Art/PostProcessing/VesselVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            var bloom = GetOrAddVolume<Bloom>(profile, path);
            bloom.threshold.value = 1.0f;           // 只让发光体晕开, 不糊画面
            bloom.intensity.value = 0.35f;
            bloom.scatter.value = 0.45f;
            bloom.highQualityFiltering.value = false; // 移动端性能

            var tonemap = GetOrAddVolume<Tonemapping>(profile, path);
            tonemap.mode.value = TonemappingMode.ACES;

            var vignette = GetOrAddVolume<Vignette>(profile, path);
            vignette.intensity.value = 0.22f;       // 舒适度: 极轻, 不压迫视野
            vignette.smoothness.value = 0.4f;

            var color = GetOrAddVolume<ColorAdjustments>(profile, path);
            color.postExposure.value = 0.3f;        // RenderScale 0.8 下补一点亮度
            color.contrast.value = 8f;
            color.saturation.value = 8f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        static T GetOrAddVolume<T>(VolumeProfile profile, string path) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var component)) return component;
            component = profile.Add<T>(true);
            // VolumeProfile 子组件是运行时对象 — 必须落为 sub-asset, 否则重载后引用悬空。
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        /// <summary>把 Audio/** 下的 SFX/环境音/TTS 配音收进 AudioCatalog(构建器按名取用)。</summary>
        public static void EnsureAudioCatalog()
        {
            AssetDatabase.Refresh();
            const string path = "Assets/_Project/Data/AudioCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(path)
                          ?? ScriptableObject.CreateInstance<AudioCatalog>();

            catalog.labAmbience = LoadClip("Assets/_Project/Audio/Ambience/ambience_lab.wav");
            catalog.vesselAmbience = LoadClip("Assets/_Project/Audio/Ambience/ambience_vessel.wav");

            var clips = new List<AudioCatalog.NamedClip>();
            foreach (var name in new[] { "select", "grab", "correct", "wrong", "quest_done",
                                         "challenge_complete", "teleport", "swallow", "heartbeat" })
            {
                var clip = LoadClip($"Assets/_Project/Audio/Sfx/{name}.wav");
                if (clip == null) Debug.LogWarning($"[Phase2] SFX clip missing: {name}");
                clips.Add(new AudioCatalog.NamedClip { name = name, clip = clip });
            }
            if (Directory.Exists("Assets/_Project/Audio/Tutor"))
                foreach (var file in Directory.GetFiles("Assets/_Project/Audio/Tutor", "*.mp3"))
                {
                    var clip = LoadClip(file.Replace('\\', '/'));
                    if (clip == null) { Debug.LogWarning("[Phase2] Tutor clip import failed: " + file); continue; }
                    clips.Add(new AudioCatalog.NamedClip
                    {
                        name = "tutor_" + Path.GetFileNameWithoutExtension(file).Substring("tutor_".Length),
                        clip = clip,
                    });
                }
            catalog.clips = clips.ToArray();

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<AudioCatalog>(path) == null)
                AssetDatabase.CreateAsset(catalog, path);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase2] AudioCatalog: {clips.Count} clips (tutor {clips.Count - 9})");
        }

        public static AudioCatalog LoadAudioCatalog() =>
            AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/_Project/Data/AudioCatalog.asset");

        static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        // -------------------------------------------------------------- manifest

        public static void EnsureManifest()
        {
            const string path = "Assets/_Project/Data/MedicalDataManifest.asset";
            var manifest = AssetDatabase.LoadAssetAtPath<MedicalDataManifest>(path)
                           ?? ScriptableObject.CreateInstance<MedicalDataManifest>();
            manifest.entities = LoadText("Assets/_Project/Data/Medical/entities.json");
            manifest.concepts = LoadText("Assets/_Project/Data/Medical/concepts.json");
            manifest.relationships = LoadText("Assets/_Project/Data/Medical/relationships.json");
            manifest.sceneDefinition = LoadText("Assets/_Project/Data/Scenes/vessel_micro_world.json");
            manifest.normalState = LoadText("Assets/_Project/Data/Simulation/normal_state.json");
            manifest.diseasedState = LoadText("Assets/_Project/Data/Simulation/diseased_state.json");
            manifest.physioModel = LoadText("Assets/_Project/Data/Simulation/physio_model.json");
            manifest.questChain = LoadText("Assets/_Project/Data/Quests/quest_chain.json");
            manifest.tutorLines = LoadText("Assets/_Project/Data/Quests/tutor_lines.json");
            manifest.challenge = LoadText("Assets/_Project/Data/Quests/challenge.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<MedicalDataManifest>(path) == null)
                AssetDatabase.CreateAsset(manifest, path);
            EditorUtility.SetDirty(manifest);
            AssetDatabase.SaveAssets();
        }

        static TextAsset LoadText(string path) =>
            AssetDatabase.LoadAssetAtPath<TextAsset>(path)
            ?? throw new FileNotFoundException("Data JSON missing: " + path);
    }
}
