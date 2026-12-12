using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Stylized Exit Portal Archway matching the reference image:
    /// Carved stone arch, golden keystone apex, emerald side rune bars, animated holographic
    /// diamond energy curtain, and gentle floating sparkles when unlocked.
    /// </summary>
    public class PortalVisual : MonoBehaviour
    {
        public bool IsUnlocked { get; private set; }

        private Material _energyMat;
        private Material _runeMat;
        private Transform _diamondCore;
        private ParticleSystem _sparkles;

        public void Build(Vector3 worldPos, Material stoneMat, Material goldMat, Shader urpLitShader, Shader portalEnergyShader)
        {
            transform.position = worldPos;
            // Face the archway toward the center of the island (-X) so the isometric camera views it cleanly!
            transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            // Base plinth
            CreatePart("PlinthL", new Vector3(-0.36f, 0.08f, 0f), new Vector3(0.24f, 0.16f, 0.28f), stoneMat, transform);
            CreatePart("PlinthR", new Vector3( 0.36f, 0.08f, 0f), new Vector3(0.24f, 0.16f, 0.28f), stoneMat, transform);

            // Side pillars (chunky sculpted stone matching the reference archway)
            CreatePart("PillarL", new Vector3(-0.37f, 0.62f, 0f), new Vector3(0.22f, 0.98f, 0.26f), stoneMat, transform);
            CreatePart("PillarR", new Vector3( 0.37f, 0.62f, 0f), new Vector3(0.22f, 0.98f, 0.26f), stoneMat, transform);

            // Angled arch shoulders
            var shoulderL = CreatePart("ShoulderL", new Vector3(-0.23f, 1.19f, 0f), new Vector3(0.35f, 0.19f, 0.26f), stoneMat, transform);
            shoulderL.transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            var shoulderR = CreatePart("ShoulderR", new Vector3( 0.23f, 1.19f, 0f), new Vector3(0.35f, 0.19f, 0.26f), stoneMat, transform);
            shoulderR.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);

            // Golden apex keystone (iconic detail from reference picture!)
            CreatePart("GoldenKeystone", new Vector3(0f, 1.33f, 0f), new Vector3(0.28f, 0.20f, 0.29f), goldMat, transform);
            CreatePart("KeystoneCrest", new Vector3(0f, 1.38f, 0.02f), new Vector3(0.16f, 0.10f, 0.30f), goldMat, transform);

            // Glowing emerald side runes
            _runeMat = new Material(urpLitShader);
            _runeMat.SetColor("_BaseColor", IsoPalette.CircuitIdle);
            _runeMat.EnableKeyword("_EMISSION");
            _runeMat.SetColor("_EmissionColor", IsoPalette.CircuitIdle * 1.1f);

            CreatePart("RuneL1", new Vector3(-0.37f, 0.50f, 0.135f), new Vector3(0.06f, 0.25f, 0.02f), _runeMat, transform);
            CreatePart("RuneL2", new Vector3(-0.37f, 0.84f, 0.135f), new Vector3(0.06f, 0.19f, 0.02f), _runeMat, transform);
            CreatePart("RuneR1", new Vector3( 0.37f, 0.50f, 0.135f), new Vector3(0.06f, 0.25f, 0.02f), _runeMat, transform);
            CreatePart("RuneR2", new Vector3( 0.37f, 0.84f, 0.135f), new Vector3(0.06f, 0.19f, 0.02f), _runeMat, transform);

            // Animated translucent energy field inside the arch
            var field = GameObject.CreatePrimitive(PrimitiveType.Quad);
            field.name = "PortalEnergyField";
            DestroyCollider(field);
            field.transform.SetParent(transform, false);
            field.transform.localPosition = new Vector3(0f, 0.64f, 0f);
            field.transform.localScale = new Vector3(0.56f, 1.12f, 1f);

            _energyMat = new Material(portalEnergyShader);
            _energyMat.SetColor("_BaseColor", IsoPalette.CircuitIdle);
            _energyMat.SetColor("_CoreColor", IsoPalette.CircuitActive);
            _energyMat.SetFloat("_Intensity", 0.45f);
            _energyMat.SetFloat("_Opacity", 0.22f);
            _energyMat.SetFloat("_Speed", 0.5f);

            var fieldMr = field.GetComponent<MeshRenderer>();
            fieldMr.sharedMaterial = _energyMat;
            fieldMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Floating glowing diamond crystal inside the portal
            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "PortalCrystal";
            DestroyCollider(crystal);
            crystal.transform.SetParent(transform, false);
            crystal.transform.localPosition = new Vector3(0f, 0.64f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            crystal.transform.localScale = new Vector3(0.16f, 0.16f, 0.04f);
            crystal.GetComponent<MeshRenderer>().sharedMaterial = _runeMat;
            _diamondCore = crystal.transform;

            // Gentle upward sparkle particles (only active when unlocked!)
            var fxGo = new GameObject("PortalSparkles");
            fxGo.transform.SetParent(transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            _sparkles = fxGo.AddComponent<ParticleSystem>();
            var main = _sparkles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(IsoPalette.CircuitActive, IsoPalette.CircuitIdle);
            main.maxParticles = 28;

            var emission = _sparkles.emission;
            emission.rateOverTime = 14f;

            var shape = _sparkles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.45f, 0.6f, 0.12f);

            var sizeOverLife = _sparkles.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var psr = fxGo.GetComponent<ParticleSystemRenderer>();
            var pMat = new Material(Shader.Find("Sprites/Default"));
            pMat.mainTexture = ProceduralTextures.GetSoftGlowTexture();
            psr.sharedMaterial = pMat;

            SetUnlocked(false);
        }

        public void SetUnlocked(bool unlocked)
        {
            IsUnlocked = unlocked;
            if (_energyMat != null)
            {
                _energyMat.SetFloat("_Intensity", unlocked ? 2.6f : 0.95f);
                _energyMat.SetFloat("_Opacity", unlocked ? 0.90f : 0.34f);
                _energyMat.SetFloat("_Speed", unlocked ? 2.0f : 0.6f);
            }
            if (_runeMat != null)
            {
                Color c = unlocked ? IsoPalette.CircuitActive : IsoPalette.CircuitIdle;
                _runeMat.SetColor("_BaseColor", c);
                _runeMat.SetColor("_EmissionColor", unlocked ? IsoPalette.CircuitActive * 2.5f : IsoPalette.CircuitIdle * 0.75f);
            }
            if (_sparkles != null)
            {
                if (unlocked && !_sparkles.isPlaying) _sparkles.Play();
                else if (!unlocked && _sparkles.isPlaying) _sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void Update()
        {
            if (_diamondCore == null) return;
            float bob = Mathf.Sin(Time.time * (IsUnlocked ? 3.5f : 1.5f)) * 0.045f;
            _diamondCore.localPosition = new Vector3(0f, 0.64f + bob, 0f);
            float spin = IsUnlocked ? 90f : 18f;
            _diamondCore.Rotate(Vector3.up, spin * Time.deltaTime, Space.World);
            float s = IsUnlocked ? 0.21f : 0.11f;
            _diamondCore.localScale = Vector3.Lerp(_diamondCore.localScale, new Vector3(s, s, 0.05f), Time.deltaTime * 6f);
        }

        private static GameObject CreatePart(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            DestroyCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        private void OnDestroy()
        {
            if (_energyMat != null) Destroy(_energyMat);
            if (_runeMat != null) Destroy(_runeMat);
        }
    }
}
