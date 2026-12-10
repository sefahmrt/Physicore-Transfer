using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShatterEffect : MonoBehaviour
{
    public static event System.Action<ShatterEffect> OnAnyShattered;
    private sealed class ShatterCleanupRunner : MonoBehaviour
    {
        public void Begin(List<GameObject> pieces, float lifetime, float shrinkDuration)
        {
            StartCoroutine(Run(pieces, lifetime, shrinkDuration));
        }

        private IEnumerator Run(List<GameObject> pieces, float lifetime, float shrinkDuration)
        {
            float waitTime = Mathf.Max(0f, lifetime - shrinkDuration);
            if (waitTime > 0f)
            {
                yield return new WaitForSeconds(waitTime);
            }

            Vector3[] initialScales = new Vector3[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                initialScales[i] = pieces[i] != null ? pieces[i].transform.localScale : Vector3.one;
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, shrinkDuration);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = 1f - Mathf.Clamp01(elapsed / duration);

                for (int i = 0; i < pieces.Count; i++)
                {
                    if (pieces[i] != null)
                    {
                        pieces[i].transform.localScale = initialScales[i] * t;
                    }
                }

                yield return null;
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] != null)
                {
                    MeshFilter mf = pieces[i].GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Destroy(mf.sharedMesh);
                    }
                    Destroy(pieces[i]);
                }
            }

            pieces.Clear();
            Destroy(gameObject);
        }
    }

    private struct PolyFace
    {
        public List<Vector3> vertices;
        public Vector3 normal;
    }

    private struct ShardData
    {
        public Mesh mesh;
        public Vector3 localCentroid;
        public float volume;
    }

    private struct DebrisSettings
    {
        public float force;
        public float radius;
        public float upward;
        public float torque;
        public float mass;
        public bool useVolumeMass;
        public float speedVariation;
        public Vector3 inheritedVelocity;
        public float bounciness;
        public float friction;
    }

    [Header("Override Mode")]
    [Tooltip("Isaretliyse DefaultShatterConfig yerine asagidaki bu nesneye ozel ayarlar kullanilir.")]
    [SerializeField] private bool overrideGlobalConfig;

    [Header("Custom Settings (When Override Enabled)")]
    [Tooltip("Kirilma aninda etrafa sacilacak maksimum parca sayisi.")]
    [Range(0, 1000)][SerializeField] private int maxPieces = 12;
    [Tooltip("Olusan kirik parcalarin boyut carpani (1 = normal, 0.5 = yari boyut, 2 = iki kat buyuk).")]
    [Range(0.2f, 3f)][SerializeField] private float pieceScaleMultiplier = 1f;
    [Tooltip("Ortalama bir kirik parcanin fiziksel kutlesi (kg). Hacim bazli kutle aciksa buyuk parcalar bundan agir, kucukler hafif olur.")]
    [Min(0.01f)][SerializeField] private float pieceMass = 0.25f;
    [Tooltip("Aktifken her parcanin kutlesi hacmiyle orantili olur.")]
    [SerializeField] private bool useVolumeBasedMass = true;
    [Tooltip("Aktifken kirik parcalar oyuncunun karakter kontrolcusuyle carpisip takilma yapmaz.")]
    [SerializeField] private bool disablePieceCollisionWithPlayer = true;
    [Tooltip("Aktifken kirik parcalar sahnedeki diger kutulara veya birbirine carpip onlari itmez; sadece zemin ve duvarlarla carpisir.")]
    [SerializeField] private bool ignoreDynamicRigidbodies = true;
    [Tooltip("Carpma noktasindan parcalara uygulanan disari firlatma hizi (m/sn).")]
    [SerializeField] private float explosionForce = 1.6f;
    [Tooltip("Patlama kuvvetinin etkili olacagi yaricap (metre).")]
    [SerializeField] private float explosionRadius = 1.8f;
    [Tooltip("Parcalarin yukari dogru sicrama egilimi.")]
    [SerializeField] private float upwardModifier = 0.25f;
    [Tooltip("Parcalarin havada donme (tork) hizi carpani.")]
    [SerializeField] private float torqueMultiplier = 0.6f;
    [Tooltip("Parcalar arasindaki rastgele hiz farki.")]
    [Range(0f, 0.8f)][SerializeField] private float speedVariation = 0.25f;
    [Tooltip("Kirilan nesne hareket halindeyse parcalar bu hizin ne kadarini devralir.")]
    [Range(0f, 1f)][SerializeField] private float inheritVelocity = 0.8f;
    [Tooltip("Parcalarin yere carpinca ziplama miktari.")]
    [Range(0f, 1f)][SerializeField] private float bounciness = 0.2f;
    [Tooltip("Parcalarin surtunmesi.")]
    [Range(0f, 1f)][SerializeField] private float friction = 0.6f;
    [Tooltip("Kirik parcalarin tamamen silinmeden once sahnede kalma suresi (saniye).")]
    [Min(0.2f)][SerializeField] private float pieceLifetime = 1.4f;
    [Tooltip("Omrunun sonunda parcalarin kuculerek kaybolma animasyonu suresi (saniye).")]
    [Min(0.05f)][SerializeField] private float shrinkDuration = 0.4f;

    private const float MinMassRatio = 0.2f;
    private const float MaxMassRatio = 3f;

    private static ShatterConfig cachedDefaultConfig;
    private static bool searchedDefaultConfig;
    private static PhysicsMaterial shardPhysicsMaterial;

    private ShatterConfig GlobalConfig
    {
        get
        {
            if (!searchedDefaultConfig)
            {
                searchedDefaultConfig = true;
                cachedDefaultConfig = Resources.Load<ShatterConfig>("DefaultShatterConfig");
            }

            return cachedDefaultConfig;
        }
    }

    private static PhysicsMaterial GetShardPhysicsMaterial(float bounce, float fric)
    {
        if (shardPhysicsMaterial == null)
        {
            shardPhysicsMaterial = new PhysicsMaterial("ShatterShard");
            shardPhysicsMaterial.hideFlags = HideFlags.HideAndDontSave;
            shardPhysicsMaterial.frictionCombine = PhysicsMaterialCombine.Average;
            shardPhysicsMaterial.bounceCombine = PhysicsMaterialCombine.Average;
        }

        shardPhysicsMaterial.bounciness = bounce;
        shardPhysicsMaterial.dynamicFriction = fric;
        shardPhysicsMaterial.staticFriction = Mathf.Clamp01(fric + 0.1f);
        return shardPhysicsMaterial;
    }

    public void Shatter(Vector3 impactPoint)
    {
        MeshFilter sourceFilter = GetComponentInChildren<MeshFilter>();
        MeshRenderer sourceRenderer = GetComponentInChildren<MeshRenderer>();

        if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null)
        {
            return;
        }

        ShatterConfig global = overrideGlobalConfig ? null : GlobalConfig;

        int targetMaxPieces = global != null ? global.maxPieces : maxPieces;
        float targetScaleMult = global != null ? global.pieceScaleMultiplier : pieceScaleMultiplier;
        float targetLifetime = global != null ? global.pieceLifetime : pieceLifetime;
        float targetShrink = global != null ? global.shrinkDuration : shrinkDuration;
        bool ignorePlayer = global != null ? global.disableCollisionWithPlayer : disablePieceCollisionWithPlayer;
        bool ignoreDynamics = global != null ? global.ignoreDynamicRigidbodies : ignoreDynamicRigidbodies;
        float inherit = global != null ? global.inheritVelocity : inheritVelocity;

        Vector3 sourceVelocity = Vector3.zero;
        Rigidbody sourceBody = GetComponent<Rigidbody>();
        if (sourceBody == null)
        {
            sourceBody = GetComponentInParent<Rigidbody>();
        }
        if (sourceBody != null && !sourceBody.isKinematic)
        {
            sourceVelocity = sourceBody.linearVelocity;
        }

        DebrisSettings settings = new DebrisSettings
        {
            force = global != null ? global.explosionForce : explosionForce,
            radius = global != null ? global.explosionRadius : explosionRadius,
            upward = global != null ? global.upwardModifier : upwardModifier,
            torque = global != null ? global.torqueMultiplier : torqueMultiplier,
            mass = global != null ? global.pieceMass : pieceMass,
            useVolumeMass = global != null ? global.useVolumeBasedMass : useVolumeBasedMass,
            speedVariation = global != null ? global.speedVariation : speedVariation,
            inheritedVelocity = sourceVelocity * inherit,
            bounciness = global != null ? global.bounciness : bounciness,
            friction = global != null ? global.friction : friction
        };

        // sharedMaterial: .material her kirilmada gereksiz bir materyal kopyasi uretiyordu (bellek sizintisi).
        Material pieceMaterial = sourceRenderer.sharedMaterial;
        int debrisLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (debrisLayer < 0)
        {
            debrisLayer = gameObject.layer;
        }

        CharacterController player = ignorePlayer ? FindAnyObjectByType<CharacterController>() : null;
        Collider[] dynamicColliders = ignoreDynamics ? CollectDynamicColliders() : null;
        Vector3 blastOrigin = impactPoint == Vector3.zero ? transform.position : impactPoint;

        List<GameObject> spawnedPieces = SpawnVoronoiBoxShards(
            sourceFilter,
            targetMaxPieces,
            targetScaleMult,
            pieceMaterial,
            debrisLayer,
            player,
            dynamicColliders,
            blastOrigin,
            settings
        );

        if (spawnedPieces.Count > 1)
        {
            IgnoreSelfPieceCollisions(spawnedPieces);
        }

        if (spawnedPieces.Count > 0)
        {
            GameObject runnerObj = new GameObject("ShatterCleanupRunner");
            ShatterCleanupRunner runner = runnerObj.AddComponent<ShatterCleanupRunner>();
            runner.Begin(spawnedPieces, targetLifetime, targetShrink);
            OnAnyShattered?.Invoke(this);
        }
    }

    private List<GameObject> SpawnVoronoiBoxShards(
        MeshFilter sourceFilter,
        int targetMaxPieces,
        float scaleMultiplier,
        Material pieceMaterial,
        int debrisLayer,
        CharacterController player,
        Collider[] dynamicColliders,
        Vector3 blastOrigin,
        DebrisSettings settings)
    {
        List<GameObject> spawnedPieces = new List<GameObject>();
        Transform meshTransform = sourceFilter.transform;
        Bounds localBounds = sourceFilter.sharedMesh.bounds;
        Vector3 localMin = localBounds.min;
        Vector3 localMax = localBounds.max;
        Vector3 localSize = localBounds.size;

        if (localSize.x < 0.001f || localSize.y < 0.001f || localSize.z < 0.001f)
        {
            return spawnedPieces;
        }

        Vector3 localImpact = meshTransform.InverseTransformPoint(blastOrigin);
        localImpact = new Vector3(
            Mathf.Clamp(localImpact.x, localMin.x, localMax.x),
            Mathf.Clamp(localImpact.y, localMin.y, localMax.y),
            Mathf.Clamp(localImpact.z, localMin.z, localMax.z)
        );

        int seedCount = Mathf.Clamp(targetMaxPieces, 0, 1000);
        List<Vector3> seeds = GenerateFractureSeeds(localBounds, localImpact, seedCount);

        // 1. gecis: butun parcalarin mesh'ini ve hacmini uret.
        List<ShardData> shards = new List<ShardData>(seeds.Count);
        float totalVolume = 0f;

        for (int i = 0; i < seeds.Count; i++)
        {
            List<PolyFace> cellFaces = CreateBoxFaces(localMin, localMax);
            Vector3 seedA = seeds[i];

            for (int j = 0; j < seeds.Count; j++)
            {
                if (i == j)
                {
                    continue;
                }

                Vector3 seedB = seeds[j];
                Vector3 toOther = seedB - seedA;
                float distSq = toOther.sqrMagnitude;
                if (distSq < 0.000001f)
                {
                    continue;
                }

                Vector3 planeNormal = toOther.normalized;
                Vector3 planePoint = (seedA + seedB) * 0.5f;
                cellFaces = ClipConvexPolyhedron(cellFaces, planePoint, planeNormal);

                if (cellFaces.Count < 4)
                {
                    break;
                }
            }

            if (cellFaces.Count < 4)
            {
                continue;
            }

            Mesh shardMesh = BuildShardMeshFromFaces(cellFaces, localBounds, scaleMultiplier, out Vector3 localCentroid, out float volume);
            if (shardMesh == null || shardMesh.vertexCount < 4)
            {
                continue;
            }

            shards.Add(new ShardData { mesh = shardMesh, localCentroid = localCentroid, volume = volume });
            totalVolume += volume;
        }

        if (shards.Count == 0)
        {
            return spawnedPieces;
        }

        float averageVolume = Mathf.Max(0.0000001f, totalVolume / shards.Count);

        // 2. gecis: parcalari sahneye koy, hacme gore kutle ver.
        Quaternion worldRot = meshTransform.rotation;
        Vector3 worldScale = meshTransform.lossyScale;

        for (int i = 0; i < shards.Count; i++)
        {
            ShardData shard = shards[i];
            Vector3 worldPos = meshTransform.TransformPoint(shard.localCentroid);
            float massRatio = settings.useVolumeMass
                ? Mathf.Clamp(shard.volume / averageVolume, MinMassRatio, MaxMassRatio)
                : 1f;

            GameObject piece = CreateDebrisPiece(
                shard.mesh,
                worldPos,
                worldRot,
                worldScale,
                pieceMaterial,
                debrisLayer,
                player,
                dynamicColliders,
                blastOrigin,
                massRatio,
                settings
            );

            spawnedPieces.Add(piece);
        }

        return spawnedPieces;
    }

    private static List<Vector3> GenerateFractureSeeds(Bounds bounds, Vector3 localImpact, int count)
    {
        List<Vector3> seeds = new List<Vector3>(count);
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3 size = bounds.size;

        int thinAxis = 0;
        float minDim = size.x;
        if (size.y < minDim)
        {
            minDim = size.y;
            thinAxis = 1;
        }
        if (size.z < minDim)
        {
            minDim = size.z;
            thinAxis = 2;
        }

        float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        bool isSlab = minDim < maxDim * 0.35f;

        // Gercek kirilmada carpma noktasi cevresinde cok sayida kucuk, uzakta az sayida buyuk parca olusur.
        int clusterCount = Mathf.Max(2, Mathf.RoundToInt(count * 0.5f));
        for (int i = 0; i < count; i++)
        {
            Vector3 p;
            if (i < clusterCount)
            {
                float falloff = Mathf.Pow(Random.value, 1.6f);
                Vector3 jitter = new Vector3(
                    Random.Range(-1f, 1f) * size.x,
                    Random.Range(-1f, 1f) * size.y,
                    Random.Range(-1f, 1f) * size.z
                ) * (0.4f * falloff);
                p = localImpact + jitter;
            }
            else
            {
                p = new Vector3(
                    Random.Range(min.x + size.x * 0.06f, max.x - size.x * 0.06f),
                    Random.Range(min.y + size.y * 0.06f, max.y - size.y * 0.06f),
                    Random.Range(min.z + size.z * 0.06f, max.z - size.z * 0.06f)
                );
            }

            if (isSlab)
            {
                float centerVal = bounds.center[thinAxis] + Random.Range(-0.08f, 0.08f) * size[thinAxis];
                p[thinAxis] = centerVal;
            }

            p.x = Mathf.Clamp(p.x, min.x + size.x * 0.03f, max.x - size.x * 0.03f);
            p.y = Mathf.Clamp(p.y, min.y + size.y * 0.03f, max.y - size.y * 0.03f);
            p.z = Mathf.Clamp(p.z, min.z + size.z * 0.03f, max.z - size.z * 0.03f);
            seeds.Add(p);
        }

        return seeds;
    }

    private static List<PolyFace> CreateBoxFaces(Vector3 min, Vector3 max)
    {
        Vector3 v000 = new Vector3(min.x, min.y, min.z);
        Vector3 v100 = new Vector3(max.x, min.y, min.z);
        Vector3 v110 = new Vector3(max.x, max.y, min.z);
        Vector3 v010 = new Vector3(min.x, max.y, min.z);
        Vector3 v001 = new Vector3(min.x, min.y, max.z);
        Vector3 v101 = new Vector3(max.x, min.y, max.z);
        Vector3 v111 = new Vector3(max.x, max.y, max.z);
        Vector3 v011 = new Vector3(min.x, max.y, max.z);

        return new List<PolyFace>(6)
        {
            new PolyFace { normal = Vector3.right, vertices = new List<Vector3> { v100, v110, v111, v101 } },
            new PolyFace { normal = Vector3.left, vertices = new List<Vector3> { v001, v011, v010, v000 } },
            new PolyFace { normal = Vector3.up, vertices = new List<Vector3> { v010, v011, v111, v110 } },
            new PolyFace { normal = Vector3.down, vertices = new List<Vector3> { v001, v000, v100, v101 } },
            new PolyFace { normal = Vector3.forward, vertices = new List<Vector3> { v101, v111, v011, v001 } },
            new PolyFace { normal = Vector3.back, vertices = new List<Vector3> { v000, v010, v110, v100 } }
        };
    }

    private static List<PolyFace> ClipConvexPolyhedron(List<PolyFace> faces, Vector3 planePoint, Vector3 planeNormal)
    {
        const float eps = 0.0001f;
        List<PolyFace> clippedFaces = new List<PolyFace>(faces.Count + 1);
        List<Vector3> capPoints = new List<Vector3>();

        for (int f = 0; f < faces.Count; f++)
        {
            PolyFace face = faces[f];
            List<Vector3> verts = face.vertices;
            if (verts == null || verts.Count < 3)
            {
                continue;
            }

            List<Vector3> newVerts = new List<Vector3>(verts.Count + 1);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 current = verts[i];
                Vector3 next = verts[(i + 1) % verts.Count];

                float dCurrent = Vector3.Dot(current - planePoint, planeNormal);
                float dNext = Vector3.Dot(next - planePoint, planeNormal);

                bool currentInside = dCurrent <= eps;
                bool nextInside = dNext <= eps;

                if (currentInside)
                {
                    newVerts.Add(current);
                    if (Mathf.Abs(dCurrent) <= eps)
                    {
                        AddUniquePoint(capPoints, current, 0.0005f);
                    }
                }

                if (currentInside != nextInside)
                {
                    float t = dCurrent / (dCurrent - dNext);
                    Vector3 intersect = Vector3.Lerp(current, next, Mathf.Clamp01(t));
                    newVerts.Add(intersect);
                    AddUniquePoint(capPoints, intersect, 0.0005f);
                }
            }

            if (newVerts.Count >= 3)
            {
                clippedFaces.Add(new PolyFace
                {
                    vertices = newVerts,
                    normal = face.normal
                });
            }
        }

        if (capPoints.Count >= 3)
        {
            SortCapVerticesCCW(capPoints, planeNormal);
            clippedFaces.Add(new PolyFace
            {
                vertices = capPoints,
                normal = planeNormal
            });
        }

        return clippedFaces;
    }

    private static void AddUniquePoint(List<Vector3> points, Vector3 candidate, float tolerance)
    {
        float tolSq = tolerance * tolerance;
        for (int i = 0; i < points.Count; i++)
        {
            if ((points[i] - candidate).sqrMagnitude <= tolSq)
            {
                return;
            }
        }
        points.Add(candidate);
    }

    private static void SortCapVerticesCCW(List<Vector3> points, Vector3 normal)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < points.Count; i++)
        {
            center += points[i];
        }
        center /= points.Count;

        Vector3 refAxis = (points[0] - center).normalized;
        if (refAxis.sqrMagnitude < 0.0001f)
        {
            refAxis = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        }
        Vector3 bitangent = Vector3.Cross(normal, refAxis).normalized;

        points.Sort((a, b) =>
        {
            Vector3 da = a - center;
            Vector3 db = b - center;
            float angleA = Mathf.Atan2(Vector3.Dot(da, bitangent), Vector3.Dot(da, refAxis));
            float angleB = Mathf.Atan2(Vector3.Dot(db, bitangent), Vector3.Dot(db, refAxis));
            return angleA.CompareTo(angleB);
        });
    }

    private static Mesh BuildShardMeshFromFaces(
        List<PolyFace> faces,
        Bounds sourceBounds,
        float scaleMultiplier,
        out Vector3 centroid,
        out float volume)
    {
        centroid = Vector3.zero;
        volume = 0f;
        int totalVerts = 0;
        Vector3 vertexAverage = Vector3.zero;

        for (int f = 0; f < faces.Count; f++)
        {
            List<Vector3> verts = faces[f].vertices;
            for (int v = 0; v < verts.Count; v++)
            {
                vertexAverage += verts[v];
                totalVerts++;
            }
        }

        if (totalVerts < 4)
        {
            return null;
        }

        vertexAverage /= totalVerts;

        // Gercek hacim ve agirlik merkezi: konveks govdenin icindeki bir noktadan tetrahedron toplami.
        // (Eski kod kose ortalamasi kullaniyordu; ortak koseler birden fazla sayildigi icin merkez kayiyordu.)
        float sumVolume = 0f;
        Vector3 weightedCentroid = Vector3.zero;
        for (int f = 0; f < faces.Count; f++)
        {
            List<Vector3> verts = faces[f].vertices;
            if (verts.Count < 3)
            {
                continue;
            }

            Vector3 a = verts[0];
            for (int t = 1; t < verts.Count - 1; t++)
            {
                Vector3 b = verts[t];
                Vector3 c = verts[t + 1];
                float tetraVolume = Mathf.Abs(Vector3.Dot(a - vertexAverage, Vector3.Cross(b - vertexAverage, c - vertexAverage))) / 6f;
                sumVolume += tetraVolume;
                weightedCentroid += tetraVolume * (vertexAverage + a + b + c) * 0.25f;
            }
        }

        if (sumVolume < 1e-9f)
        {
            return null;
        }

        centroid = weightedCentroid / sumVolume;
        volume = sumVolume;

        List<Vector3> meshVertices = new List<Vector3>();
        List<Vector2> meshUVs = new List<Vector2>();
        List<int> meshTriangles = new List<int>();

        Vector3 bMin = sourceBounds.min;
        Vector3 bSize = sourceBounds.size;

        for (int f = 0; f < faces.Count; f++)
        {
            PolyFace face = faces[f];
            List<Vector3> verts = face.vertices;
            if (verts.Count < 3)
            {
                continue;
            }

            int baseIndex = meshVertices.Count;
            for (int v = 0; v < verts.Count; v++)
            {
                Vector3 localPos = verts[v];
                meshVertices.Add((localPos - centroid) * scaleMultiplier);
                meshUVs.Add(ComputeBoxUV(localPos, face.normal, bMin, bSize));
            }

            Vector3 v0 = meshVertices[baseIndex];
            Vector3 v1 = meshVertices[baseIndex + 1];
            Vector3 v2 = meshVertices[baseIndex + 2];
            bool flipWinding = Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), face.normal) < 0f;

            for (int t = 1; t < verts.Count - 1; t++)
            {
                if (flipWinding)
                {
                    meshTriangles.Add(baseIndex);
                    meshTriangles.Add(baseIndex + t + 1);
                    meshTriangles.Add(baseIndex + t);
                }
                else
                {
                    meshTriangles.Add(baseIndex);
                    meshTriangles.Add(baseIndex + t);
                    meshTriangles.Add(baseIndex + t + 1);
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(meshVertices);
        mesh.SetUVs(0, meshUVs);
        mesh.SetTriangles(meshTriangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Vector2 ComputeBoxUV(Vector3 localPos, Vector3 normal, Vector3 bMin, Vector3 bSize)
    {
        Vector3 normPos = new Vector3(
            bSize.x > 0.0001f ? (localPos.x - bMin.x) / bSize.x : 0.5f,
            bSize.y > 0.0001f ? (localPos.y - bMin.y) / bSize.y : 0.5f,
            bSize.z > 0.0001f ? (localPos.z - bMin.z) / bSize.z : 0.5f
        );

        Vector3 absN = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
        if (absN.x >= absN.y && absN.x >= absN.z)
        {
            return new Vector2(normPos.z, normPos.y);
        }
        if (absN.y >= absN.x && absN.y >= absN.z)
        {
            return new Vector2(normPos.x, normPos.z);
        }
        return new Vector2(normPos.x, normPos.y);
    }

    private Collider[] CollectDynamicColliders()
    {
        Rigidbody[] bodies = FindObjectsByType<Rigidbody>();
        List<Collider> result = new List<Collider>();

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody rb = bodies[i];
            if (rb == null || rb.isKinematic || rb.gameObject == gameObject)
            {
                continue;
            }

            Collider[] cols = rb.GetComponentsInChildren<Collider>();
            for (int j = 0; j < cols.Length; j++)
            {
                if (cols[j] != null && cols[j].enabled)
                {
                    result.Add(cols[j]);
                }
            }
        }

        return result.ToArray();
    }

    private static void IgnoreSelfPieceCollisions(List<GameObject> pieces)
    {
        Collider[] pieceColliders = new Collider[pieces.Count];
        for (int i = 0; i < pieces.Count; i++)
        {
            pieceColliders[i] = pieces[i] != null ? pieces[i].GetComponent<Collider>() : null;
        }

        for (int i = 0; i < pieceColliders.Length; i++)
        {
            if (pieceColliders[i] == null)
            {
                continue;
            }

            for (int j = i + 1; j < pieceColliders.Length; j++)
            {
                if (pieceColliders[j] != null)
                {
                    Physics.IgnoreCollision(pieceColliders[i], pieceColliders[j], true);
                }
            }
        }
    }

    private GameObject CreateDebrisPiece(
        Mesh pieceMesh,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Material pieceMaterial,
        int debrisLayer,
        CharacterController player,
        Collider[] dynamicColliders,
        Vector3 blastOrigin,
        float massRatio,
        DebrisSettings settings)
    {
        GameObject piece = new GameObject("ShatterPiece");
        piece.layer = debrisLayer;
        piece.transform.SetPositionAndRotation(position, rotation);
        piece.transform.localScale = scale;

        MeshFilter mf = piece.AddComponent<MeshFilter>();
        mf.sharedMesh = pieceMesh;

        MeshRenderer mr = piece.AddComponent<MeshRenderer>();
        mr.sharedMaterial = pieceMaterial;

        MeshCollider mc = piece.AddComponent<MeshCollider>();
        mc.sharedMesh = pieceMesh;
        mc.convex = true;
        mc.sharedMaterial = GetShardPhysicsMaterial(settings.bounciness, settings.friction);

        Rigidbody rb = piece.AddComponent<Rigidbody>();
        rb.mass = Mathf.Max(0.002f, settings.mass * massRatio);
        rb.maxDepenetrationVelocity = 1.5f;
        // Hafif parcalar havada daha cok yavaslar, agir parcalar daha az.
        rb.linearDamping = Mathf.Lerp(0.6f, 0.25f, Mathf.InverseLerp(MinMassRatio, MaxMassRatio, massRatio));
        rb.angularDamping = 0.6f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        if (player != null)
        {
            Physics.IgnoreCollision(mc, player, true);
        }

        if (dynamicColliders != null)
        {
            for (int i = 0; i < dynamicColliders.Length; i++)
            {
                if (dynamicColliders[i] != null)
                {
                    Physics.IgnoreCollision(mc, dynamicColliders[i], true);
                }
            }
        }

        // Patlama: carpma noktasindan uzaklastikca hiz azalir, kucuk parcalar biraz daha hizli firlar.
        Vector3 offset = position - blastOrigin;
        float dist = offset.magnitude;
        Vector3 dir = dist > 0.0001f ? offset / dist : Random.onUnitSphere;

        float falloff = Mathf.Lerp(1f, 0.2f, Mathf.Clamp01(dist / Mathf.Max(0.01f, settings.radius)));
        float sizeBoost = Mathf.Clamp(Mathf.Pow(massRatio, -0.25f), 0.8f, 1.4f);
        float variation = Random.Range(1f - settings.speedVariation, 1f + settings.speedVariation);
        float speed = settings.force * falloff * sizeBoost * variation;

        Vector3 launch = (dir + Vector3.up * settings.upward) * speed;
        rb.linearVelocity = launch + settings.inheritedVelocity;

        // Kucuk parcalar daha hizli doner.
        float spin = settings.force * settings.torque * Random.Range(0.6f, 1.4f) * Mathf.Clamp(Mathf.Pow(massRatio, -0.33f), 0.7f, 1.6f);
        rb.angularVelocity = Random.onUnitSphere * spin;

        return piece;

        
    }

    
}
