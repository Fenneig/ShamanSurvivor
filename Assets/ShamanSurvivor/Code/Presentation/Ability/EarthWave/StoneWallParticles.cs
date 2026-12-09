using System.Collections.Generic;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    internal sealed class StoneWallParticles
    {
        private sealed class ParticleDefaults
        {
            public ParticleSystem System;
            public Vector3 ShapeScale;
            public ParticleSystem.Burst[] Bursts;
            public ParticleSystem.MinMaxCurve RateOverTime, RateOverDistance;
            public int MaxParticles;
        }

        private readonly List<ParticleDefaults> _particleDefaults = new();
        private readonly ParticleSystem _appearParticles, _breakParticles;

        public bool HasLiveBreakParticles => _breakParticles != null && _breakParticles.IsAlive(true);

        public StoneWallParticles(ParticleSystem appear, ParticleSystem disappear)
        {
            _appearParticles = appear;
            _breakParticles = disappear;
            CacheParticles(appear);
            CacheParticles(disappear);
        }

        public void Reset()
        {
            StopParticles(_appearParticles);
            StopParticles(_breakParticles);
        }

        public void PlayAppear()
        {
            if (_appearParticles != null) _appearParticles.Play(true);
        }

        public void PlayBreak()
        {
            StopParticles(_appearParticles);
            if (_breakParticles != null) _breakParticles.Play(true);
        }

        public void Configure(float width, float thickness, bool scaleWithWall, float referenceWidth, float referenceThickness, int maxParticles)
        {
            float widthRatio = scaleWithWall ? width / Mathf.Max(0.01f, referenceWidth) : 1f;
            float depthRatio = scaleWithWall
                ? thickness / Mathf.Max(0.01f, referenceThickness)
                : 1f;
            
            foreach (var defaults in _particleDefaults)
            {
                var system = defaults.System;
                if (system == null) continue;
                var shape = system.shape;
                
                if (shape.enabled)
                    shape.scale = Vector3.Scale(defaults.ShapeScale, new Vector3(widthRatio, depthRatio, 1f));
                
                var main = system.main;
                main.maxParticles = scaleWithWall
                    ? Mathf.Clamp(Mathf.CeilToInt(defaults.MaxParticles * widthRatio), 1,
                        Mathf.Max(1, maxParticles))
                    : defaults.MaxParticles;
                float countRatio = scaleWithWall
                    ? Mathf.Min(widthRatio, (float)main.maxParticles / Mathf.Max(1, defaults.MaxParticles))
                    : 1f;
                var emission = system.emission;
                emission.rateOverTime = ScaleCount(defaults.RateOverTime, countRatio);
                emission.rateOverDistance = ScaleCount(defaults.RateOverDistance, countRatio);
                
                for (int i = 0; i < defaults.Bursts.Length; i++)
                {
                    var burst = defaults.Bursts[i];
                    burst.count = ScaleCount(burst.count, countRatio);
                    emission.SetBurst(i, burst);
                }
            }
        }

        public void SetPaused(bool paused)
        {
            foreach (var defaults in _particleDefaults)
                PauseParticles(defaults.System, paused);
        }

        private void CacheParticles(ParticleSystem root)
        {
            if (root == null) 
                return;
            
            foreach (ParticleSystem system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (_particleDefaults.Exists(p => p.System == system)) continue;
                var emission = system.emission;
                var bursts = new ParticleSystem.Burst[emission.burstCount];
                emission.GetBursts(bursts);
                _particleDefaults.Add(new ParticleDefaults
                {
                    System = system, ShapeScale = system.shape.scale,
                    Bursts = bursts, RateOverTime = emission.rateOverTime,
                    RateOverDistance = emission.rateOverDistance,
                    MaxParticles = system.main.maxParticles
                });
            }
        }

        private static ParticleSystem.MinMaxCurve ScaleCount(ParticleSystem.MinMaxCurve curve, float factor)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant:
                    curve.constant *= factor; break;
                case ParticleSystemCurveMode.TwoConstants:
                    curve.constantMin *= factor;
                    curve.constantMax *= factor;
                    break;
                default:
                    curve.curveMultiplier *= factor; break;
            }

            return curve;
        }

        private static void PauseParticles(ParticleSystem p, bool paused)
        {
            if (p == null)
                return;
            
            if (paused && p.isPlaying)
                p.Pause(false);
            else if (!paused && p.isPaused)
                p.Play(false);
        }

        private static void StopParticles(ParticleSystem p)
        {
            if (p != null) 
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
