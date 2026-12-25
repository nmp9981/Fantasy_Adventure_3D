using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>
    /// 몬스터의 몸동작. 서 있으면 숨 쉬고, 움직이면 다리로 걷거나(다리가 있는 종류) 통통 뛰고(없는 종류),
    /// 기어가거나(달팽이류) 날아간다(비행 종류). 쓰러지면 넘어지거나 떨어진 뒤 줄어든다.
    /// 값은 Resources/Game/monster_motion.json 에서 읽는다.
    /// </summary>
    public class MonsterMotion : MonoBehaviour
    {
        [Serializable]
        public class Settings
        {
            public string[] flying = new string[0], crawling = new string[0];
            public float legSwing, legLift, stepsPerSecond, hopHeight, bodyRoll, hoverHeight, hoverBob, wingSwing, deathHop, deathSeconds, fadeSeconds;
            public float wanderRadius, wanderSpeed, wanderPauseMin, wanderPauseMax;
        }

        static Settings _settings;
        /// <summary>파일에서 읽은 동작 값.</summary>
        public static Settings Values
        {
            get
            {
                if (_settings == null)
                {
                    var asset = Resources.Load<TextAsset>("Game/monster_motion");
                    _settings = asset != null ? JsonUtility.FromJson<Settings>(asset.text) : new Settings();
                }
                return _settings;
            }
        }

        /// <summary>움직이는 부위 하나: 다리(phase 만큼 어긋나게 흔든다) 또는 날개(side 쪽으로 퍼덕인다).</summary>
        public class Limb
        {
            public Transform pivot;
            public Vector3 home;
            public bool wing;
            public float phase, side;
        }

        Transform _look;
        List<Limb> _limbs = new List<Limb>();
        Vector3[] _points = new Vector3[0];
        Vector3 _last;
        float _seed, _cycle, _move, _deadTime = -1f;
        bool _legs;

        /// <summary>날아다니는 종류인가.</summary>
        public bool Flying { get; private set; }
        /// <summary>기어 다니는 종류인가.</summary>
        public bool Crawling { get; private set; }
        /// <summary>움직이는 다리와 날개.</summary>
        public IReadOnlyList<Limb> Limbs => _limbs;
        /// <summary>지금 이동 동작을 하는 정도(0~1).</summary>
        public float Moving => _move;

        /// <summary>모습(look)과 움직일 부위를 연결한다. 모델을 만든 직후에 부른다.</summary>
        public void Setup(string kind, Transform look, List<Limb> limbs, Vector3[] points)
        {
            _look = look; _limbs = limbs; _points = points;
            Flying = Array.IndexOf(Values.flying, kind) >= 0;
            Crawling = Array.IndexOf(Values.crawling, kind) >= 0;
            _legs = limbs.Exists(l => !l.wing);
            _last = transform.position;
        }

        /// <summary>쓰러진 뒤 흐른 시간(초)을 알려 준다. 살아 있으면 음수.</summary>
        public void SetDeadTime(float seconds) => _deadTime = seconds;

        void Start() => _seed = UnityEngine.Random.value * Mathf.PI * 2f;

        void LateUpdate()
        {
            if (_look == null) return;
            var v = Values;
            var facing = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), 0.55f);

            Vector3 step = transform.position - _last; step.y = 0f;
            _last = transform.position;
            float dt = Time.deltaTime;
            // 부활처럼 한 번에 멀리 옮겨진 것은 걸음으로 치지 않는다.
            bool moved = _deadTime < 0f && dt > 0f && step.magnitude < 1f && step.magnitude > 0.05f * dt;
            _move = Mathf.MoveTowards(_move, moved ? 1f : 0f, dt * 6f);

            if (_deadTime >= 0f) { Die(facing, _deadTime); return; }

            _cycle += dt * v.stepsPerSecond * Mathf.PI * 2f * (_move > 0f ? 1f : 0f);
            float breathe = Mathf.Sin(Time.time * 4.5f + _seed);
            float tall = 1f + 0.045f * breathe, wide = 1f - 0.028f * breathe, deep = wide;
            float lift = 0f, roll = 0f, pitch = 0f;
            float s = Mathf.Sin(_cycle);

            if (Flying)
            {
                lift = v.hoverHeight + v.hoverBob * Mathf.Sin(Time.time * 3f + _seed);
                pitch = 12f * _move;                                   // 앞으로 기울여 날아간다
            }
            else if (Crawling)
            {
                deep *= 1f + 0.14f * s * _move;                        // 몸을 늘였다 당기며 긴다
                tall *= 1f - 0.06f * s * _move;
            }
            else if (_legs)
            {
                lift = Mathf.Abs(s) * 0.035f * _move;
                roll = s * v.bodyRoll * _move;
            }
            else
            {
                float hop = Mathf.Abs(s);
                lift = hop * v.hopHeight * _move;
                float squash = (0.35f - hop) * 0.3f * _move;           // 땅에 닿을 때 납작해진다
                tall *= 1f - squash; wide *= 1f + squash * 0.6f; deep = wide;
            }

            float flap = Mathf.Sin(Time.time * (9f + 6f * _move) + _seed) * v.wingSwing;
            foreach (var limb in _limbs)
            {
                if (limb.wing)
                {
                    limb.pivot.localRotation = Quaternion.Euler(0f, 0f, limb.side * flap);
                    continue;
                }
                float swing = Flying ? 0f : Mathf.Sin(_cycle + limb.phase) * _move;
                limb.pivot.localRotation = Quaternion.Euler(swing * v.legSwing, 0f, 0f);
                limb.pivot.localPosition = limb.home + Vector3.up * (Mathf.Max(0f, swing) * v.legLift);
            }

            _look.rotation = facing * Quaternion.Euler(pitch, 0f, roll);
            _look.localScale = new Vector3(wide, tall, deep);
            _look.localPosition = new Vector3(0f, 0.5f * (tall - 1f) + lift, 0f);     // 발(-0.5)은 바닥에 붙어 있다
        }

        /// <summary>
        /// 쓰러짐: 걷는 종류는 살짝 튀어 올랐다가 옆으로 넘어지고, 비행 종류는 돌면서 떨어진다.
        /// 마지막에 바닥에서 줄어들어 사라진다.
        /// </summary>
        void Die(Quaternion facing, float t)
        {
            var v = Values;
            float fall = Mathf.Clamp01(t / (v.deathSeconds * 0.45f));
            float shrink = 1f - Mathf.Clamp01((t - (v.deathSeconds - v.fadeSeconds)) / v.fadeSeconds);
            float roll = 90f * fall * fall;
            float spin = Flying ? 360f * fall : 0f;
            float lift = Flying ? v.hoverHeight * (1f - fall * fall) : Mathf.Sin(fall * Mathf.PI) * v.deathHop;

            // 화면에서 옆으로 넘어지도록 월드의 앞뒤 축을 기준으로 돌린다.
            var world = Quaternion.AngleAxis(roll, Vector3.forward) * Quaternion.Euler(0f, spin, 0f) * facing;
            _look.rotation = world;
            var local = _look.localRotation;
            float lowest = _points.Length > 0 ? float.MaxValue : -0.5f;
            foreach (var p in _points) lowest = Mathf.Min(lowest, (local * p).y);
            float ground = -0.5f - lowest * shrink;            // 가장 낮은 곳이 바닥에 닿게
            _look.localScale = Vector3.one * shrink;
            _look.localPosition = new Vector3(0f, ground + lift, 0f);

            foreach (var limb in _limbs)
                if (!limb.wing) limb.pivot.localRotation = Quaternion.Euler(-v.legSwing * fall, 0f, 0f);
        }
    }
}
