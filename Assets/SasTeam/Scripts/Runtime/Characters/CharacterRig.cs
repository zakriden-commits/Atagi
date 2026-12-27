using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SasTeam.Data;

namespace SasTeam.Characters
{
    /// <summary>Имена действий. Совпадают с именами состояний аниматора и клипов Mixamo.</summary>
    public static class AnimNames
    {
        public const string PunchLeft = "PunchLeft";
        public const string PunchRight = "PunchRight";
        public const string HookLeft = "HookLeft";
        public const string HookRight = "HookRight";
        public const string Uppercut = "Uppercut";
        public const string Block = "Block";
        public const string DodgeLeft = "DodgeLeft";
        public const string DodgeRight = "DodgeRight";
        public const string Hit = "Hit";
        public const string Knockdown = "Knockdown";
        public const string GetUp = "GetUp";
        public const string Celebrate = "Celebrate";
        public const string Sad = "Sad";
        public const string Hug = "Hug";
        public const string Handshake = "Handshake";
        public const string Belt = "Belt";
        public const string Walk = "Walk";
        public const string Idle = "Idle";

        /// <summary>Все действия, которые нужно поддерживать в аниматоре.</summary>
        public static readonly string[] All =
        {
            PunchLeft, PunchRight, HookLeft, HookRight, Uppercut, Block, DodgeLeft, DodgeRight,
            Hit, Knockdown, GetUp, Celebrate, Sad, Hug, Handshake, Belt
        };

        /// <summary>Действия, которые после проигрывания остаются в позе.</summary>
        public static bool IsHold(string action) => action == Knockdown || action == Sad || action == Hug || action == Belt;
    }

    /// <summary>Имена костей. Совпадают с иерархией, которую создаёт редактор, и с Mixamo (после переименования).</summary>
    public static class BoneNames
    {
        public const string Root = "Root";
        public const string Hips = "Hips";
        public const string Spine = "Spine";
        public const string Chest = "Chest";
        public const string Neck = "Neck";
        public const string Head = "Head";
        public const string ShoulderL = "Shoulder_L";
        public const string UpperArmL = "UpperArm_L";
        public const string ForearmL = "Forearm_L";
        public const string HandL = "Hand_L";
        public const string ShoulderR = "Shoulder_R";
        public const string UpperArmR = "UpperArm_R";
        public const string ForearmR = "Forearm_R";
        public const string HandR = "Hand_R";
        public const string ThighL = "Thigh_L";
        public const string CalfL = "Calf_L";
        public const string ThighR = "Thigh_R";
        public const string CalfR = "Calf_R";
    }

    /// <summary>
    /// Скелет персонажа. Если в аниматоре есть клип с именем действия (Mixamo) — проигрывается он.
    /// Иначе работает процедурная заглушка: кости поворачиваются по заранее заданным позам.
    /// Поэтому игра работает до импорта моделей.
    /// </summary>
    public class CharacterRig : MonoBehaviour
    {
        public Transform Root;
        public Transform Hips;
        public Transform Spine;
        public Transform Chest;
        public Transform Head;
        public Transform UpperArmL;
        public Transform ForearmL;
        public Transform UpperArmR;
        public Transform ForearmR;
        public Transform ThighL;
        public Transform ThighR;
        public Transform CameraPivot;

        public Animator Animator;
        public FighterAppearance Appearance = new FighterAppearance();

        private readonly HashSet<string> clipNames = new HashSet<string>();
        private readonly Dictionary<Transform, Quaternion> restPose = new Dictionary<Transform, Quaternion>();
        private Coroutine actionRoutine;
        private float moveSpeed;
        private float walkPhase;
        private bool bound;

        private void Awake()
        {
            if (!bound) AutoBind();
        }

        private void Update()
        {
            UpdateProceduralLocomotion();
        }

        /// <summary>Найти кости и аниматор по именам в иерархии и собрать список клипов.</summary>
        public void AutoBind()
        {
            bound = true;
            if (Animator == null) Animator = GetComponentInChildren<Animator>();
            Root = FindDeep(transform, BoneNames.Root) ?? transform;
            Hips = FindDeep(transform, BoneNames.Hips) ?? Root;
            Spine = FindDeep(transform, BoneNames.Spine) ?? Hips;
            Chest = FindDeep(transform, BoneNames.Chest) ?? Spine;
            Head = FindDeep(transform, BoneNames.Head) ?? Chest;
            UpperArmL = FindDeep(transform, BoneNames.UpperArmL) ?? Chest;
            ForearmL = FindDeep(transform, BoneNames.ForearmL) ?? UpperArmL;
            UpperArmR = FindDeep(transform, BoneNames.UpperArmR) ?? Chest;
            ForearmR = FindDeep(transform, BoneNames.ForearmR) ?? UpperArmR;
            ThighL = FindDeep(transform, BoneNames.ThighL) ?? Hips;
            ThighR = FindDeep(transform, BoneNames.ThighR) ?? Hips;
            CameraPivot = FindDeep(transform, "CameraPivot");

            restPose.Clear();
            foreach (Transform t in GetComponentsInChildren<Transform>())
            {
                if (IsBone(t.name) && !restPose.ContainsKey(t)) restPose.Add(t, t.localRotation);
            }
            if (Root != null && !restPose.ContainsKey(Root)) restPose.Add(Root, Root.localRotation);

            clipNames.Clear();
            if (Animator != null && Animator.runtimeAnimatorController != null)
            {
                foreach (AnimationClip clip in Animator.runtimeAnimatorController.animationClips)
                {
                    if (clip != null && clip.length > 0.01f) clipNames.Add(clip.name);
                }
            }
        }

        private static bool IsBone(string name)
        {
            return name == BoneNames.Root || name == BoneNames.Hips || name == BoneNames.Spine || name == BoneNames.Chest
                || name == BoneNames.Head || name == BoneNames.UpperArmL || name == BoneNames.ForearmL
                || name == BoneNames.UpperArmR || name == BoneNames.ForearmR || name == BoneNames.ThighL
                || name == BoneNames.ThighR || name == BoneNames.CalfL || name == BoneNames.CalfR;
        }

        /// <summary>Поиск потомка по имени (рекурсивно).</summary>
        public static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDeep(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Есть ли клип Mixamo для действия.</summary>
        public bool HasClip(string action) => clipNames.Contains(action);

        /// <summary>Применить внешность: кожа, волосы, шорты, перчатки (по префиксам имён частей тела).</summary>
        public void ApplyAppearance(FighterAppearance appearance)
        {
            Appearance = appearance;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r.name.StartsWith("Skin")) r.material.color = appearance.Skin;
                else if (r.name.StartsWith("Hair")) r.material.color = appearance.Hair;
                else if (r.name.StartsWith("Shorts")) r.material.color = appearance.Shorts;
                else if (r.name.StartsWith("Gloves")) r.material.color = appearance.Gloves;
                else if (r.name.StartsWith("Beard")) r.gameObject.SetActive(appearance.HasBeard);
            }
            float scale = Mathf.Clamp(appearance.HeightScale, 0.85f, 1.15f);
            transform.localScale = Vector3.one * scale;
        }

        /// <summary>Проиграть действие: клип Mixamo, если есть; иначе процедурная поза.</summary>
        public void Play(string action, float duration = 0.5f)
        {
            if (clipNames.Contains(action))
            {
                Animator.SetTrigger(action);
                return;
            }
            if (actionRoutine != null) StopCoroutine(actionRoutine);
            ResetPose();
            actionRoutine = StartCoroutine(ProceduralAction(action, duration));
        }

        /// <summary>Сбросить позу в исходную (вызывается при смене действия).</summary>
        public void ResetPose()
        {
            foreach (KeyValuePair<Transform, Quaternion> pair in restPose)
            {
                if (pair.Key != null) pair.Key.localRotation = pair.Value;
            }
        }

        /// <summary>Установить скорость передвижения (0..1) для аниматора и процедурной походки.</summary>
        public void SetMoveSpeed(float speed01)
        {
            moveSpeed = Mathf.Clamp01(speed01);
            if (Animator != null && Animator.isActiveAndEnabled)
            {
                Animator.SetFloat(AnimParamNames.MoveSpeed, moveSpeed);
                Animator.SetBool(AnimParamNames.IsMoving, moveSpeed > 0.05f);
            }
        }

        /// <summary>Повернуть персонажа к цели (по горизонтали).</summary>
        public void FaceTowards(Vector3 target, float speed = 8f)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * speed);
        }

        /// <summary>Мгновенно развернуть персонажа к цели.</summary>
        public void LookAtImmediate(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        // ------------------------- Процедурная анимация -------------------------

        private IEnumerator ProceduralAction(string action, float duration)
        {
            List<KeyValuePair<Transform, Vector3>> pose = BuildPose(action);
            if (pose.Count == 0)
            {
                actionRoutine = null;
                yield break;
            }
            float half = Mathf.Max(0.05f, duration * 0.5f);
            float t = 0f;
            if (AnimNames.IsHold(action))
            {
                // Удерживаемая поза: плавно входим и остаёмся в ней до следующего действия.
                while (t < half)
                {
                    t += Time.deltaTime;
                    ApplyPose(pose, Mathf.Clamp01(t / half));
                    yield return null;
                }
                ApplyPose(pose, 1f);
                actionRoutine = null;
                yield break;
            }
            // Кратковременное действие: вход в позу и возврат.
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = t < half ? t / half : Mathf.Max(0f, 1f - (t - half) / half);
                ApplyPose(pose, Mathf.Clamp01(k));
                yield return null;
            }
            ResetPose();
            actionRoutine = null;
        }

        private void ApplyPose(List<KeyValuePair<Transform, Vector3>> pose, float k)
        {
            foreach (KeyValuePair<Transform, Vector3> p in pose)
            {
                if (p.Key == null || !restPose.ContainsKey(p.Key)) continue;
                Quaternion rest = restPose[p.Key];
                p.Key.localRotation = Quaternion.Slerp(rest, rest * Quaternion.Euler(p.Value), k);
            }
        }

        /// <summary>Позы для процедурной заглушки (углы в градусах относительно исходной позы).</summary>
        private List<KeyValuePair<Transform, Vector3>> BuildPose(string action)
        {
            var list = new List<KeyValuePair<Transform, Vector3>>();
            void Add(Transform bone, float x, float y = 0f, float z = 0f)
            {
                if (bone != null && restPose.ContainsKey(bone)) list.Add(new KeyValuePair<Transform, Vector3>(bone, new Vector3(x, y, z)));
            }

            switch (action)
            {
                case AnimNames.PunchLeft:
                    Add(UpperArmL, -80f); Add(ForearmL, -15f); Add(Chest, 0f, 15f); break;
                case AnimNames.PunchRight:
                    Add(UpperArmR, -80f); Add(ForearmR, -15f); Add(Chest, 0f, -15f); break;
                case AnimNames.HookLeft:
                    Add(UpperArmL, -90f); Add(ForearmL, -90f); Add(Chest, 0f, -25f); break;
                case AnimNames.HookRight:
                    Add(UpperArmR, -90f); Add(ForearmR, -90f); Add(Chest, 0f, 25f); break;
                case AnimNames.Uppercut:
                    Add(UpperArmR, -30f); Add(ForearmR, -110f); Add(Spine, -10f); Add(Chest, 0f, -15f); break;
                case AnimNames.Block:
                    Add(UpperArmL, -120f); Add(ForearmL, -100f); Add(UpperArmR, -120f); Add(ForearmR, -100f); Add(Head, 10f); break;
                case AnimNames.DodgeLeft:
                    Add(Spine, 0f, 0f, 12f); Add(Head, 0f, 0f, 8f); break;
                case AnimNames.DodgeRight:
                    Add(Spine, 0f, 0f, -12f); Add(Head, 0f, 0f, -8f); break;
                case AnimNames.Hit:
                    Add(Head, 18f, 0f, 10f); Add(Chest, 10f); break;
                case AnimNames.Knockdown:
                    Add(Root, 85f); break;
                case AnimNames.Celebrate:
                    Add(UpperArmL, 0f, 0f, 160f); Add(UpperArmR, 0f, 0f, -160f); break;
                case AnimNames.Sad:
                    Add(Head, 40f); Add(Chest, 20f); break;
                case AnimNames.Hug:
                    Add(UpperArmL, -60f, 0f, 30f); Add(ForearmL, -80f); Add(UpperArmR, -60f, 0f, -30f); Add(ForearmR, -80f); break;
                case AnimNames.Handshake:
                    Add(UpperArmR, -70f); Add(ForearmR, -70f); break;
                case AnimNames.Belt:
                    Add(UpperArmL, -70f); Add(UpperArmR, -70f); break;
                default:
                    break;
            }
            return list;
        }

        private void UpdateProceduralLocomotion()
        {
            if (clipNames.Count > 0 || !bound) return;
            if (moveSpeed > 0.05f)
            {
                walkPhase += Time.deltaTime * 9f * moveSpeed;
                float swing = Mathf.Sin(walkPhase) * 28f * moveSpeed;
                if (ThighL != null && restPose.ContainsKey(ThighL)) ThighL.localRotation = restPose[ThighL] * Quaternion.Euler(swing, 0f, 0f);
                if (ThighR != null && restPose.ContainsKey(ThighR)) ThighR.localRotation = restPose[ThighR] * Quaternion.Euler(-swing, 0f, 0f);
            }
            else
            {
                if (ThighL != null && restPose.ContainsKey(ThighL)) ThighL.localRotation = Quaternion.Slerp(ThighL.localRotation, restPose[ThighL], Time.deltaTime * 8f);
                if (ThighR != null && restPose.ContainsKey(ThighR)) ThighR.localRotation = Quaternion.Slerp(ThighR.localRotation, restPose[ThighR], Time.deltaTime * 8f);
            }
        }
    }

    /// <summary>Имена параметров аниматора.</summary>
    public static class AnimParamNames
    {
        public const string MoveSpeed = "MoveSpeed";
        public const string IsMoving = "IsMoving";
    }
}
