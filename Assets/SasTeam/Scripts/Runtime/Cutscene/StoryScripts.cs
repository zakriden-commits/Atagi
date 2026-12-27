using System;
using System.Collections;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Core;
using SasTeam.Data;

namespace SasTeam.Cutscene
{
    /// <summary>Участники сцены: тренер и ученик с их перемещающими компонентами.</summary>
    public class StoryCast
    {
        public CharacterRig Trainer;
        public CharacterRig Student;
        public CharacterMover StudentMover;
        public string StudentName = "Ученик";
    }

    /// <summary>
    /// Сценарии катсцен: знакомство, вызов на бой, объятия после победы, поражение, чемпионский пояс.
    /// Реплики идут субтитрами; аудио-слоты подставляются, когда озвучка готова.
    /// </summary>
    public static class StoryScripts
    {
        /// <summary>Длительность реплики по её длине (примерно 13 символов в секунду).</summary>
        private static float LineDuration(string text) => Mathf.Clamp(text.Length / 13f, 1.8f, 9f);

        /// <summary>Тренер идёт к точке в катсцене: ввод игрока здесь не используется, поэтому двигаем трансформ напрямую.</summary>
        private static IEnumerator WalkTrainer(CharacterRig trainer, Vector3 target, float speed)
        {
            if (trainer == null) yield break;
            target.y = trainer.transform.position.y;
            float guard = 0f;
            while (Vector3.Distance(trainer.transform.position, target) > 0.12f && guard < 20f)
            {
                guard += Time.deltaTime;
                trainer.SetMoveSpeed(speed / 4f);
                trainer.FaceTowards(target, 8f);
                trainer.transform.position = Vector3.MoveTowards(trainer.transform.position, target, speed * Time.deltaTime);
                yield return null;
            }
            trainer.SetMoveSpeed(0f);
        }

        /// <summary>Реплика тренера или ученика с субтитром.</summary>
        private static IEnumerator Line(string speaker, string text, string slot)
        {
            yield return CutsceneDirector.Say(speaker, text, LineDuration(text), slot);
        }

        /// <summary>Знакомство: новичок подходит, говорит, тренер пожимает руку и отвечает.</summary>
        public static IEnumerator Recruitment(StoryCast cast, Vector3 meetPoint)
        {
            CameraDirector.Show("CamRecruit");
            yield return CutsceneDirector.Walk(cast.StudentMover, meetPoint, 1.9f);
            cast.StudentMover.Stop();
            yield return CutsceneDirector.LookAt(cast.Trainer, cast.Student.transform.position, 0.5f);
            cast.Student.LookAtImmediate(cast.Trainer.transform.position);
            yield return Line(cast.StudentName,
                "Обучите меня, пожалуйста. Говорят, что к вам в зал никто не заходит, но я буду первым. Я не считаю, что вы плохой тренер.",
                AudioManager.Slots.DialogueStudent);
            cast.Student.Play(AnimNames.Handshake, 1.4f);
            yield return CutsceneDirector.Act(cast.Trainer, AnimNames.Handshake, 1.4f);
            yield return Line("Тренер", "Идём работать.", AudioManager.Slots.DialogueTrainer);
            CameraDirector.ResetToPlayer();
        }

        /// <summary>Вызов на бой: тренер останавливает ученика у груши и объявляет о контракте.</summary>
        public static IEnumerator FightCall(StoryCast cast, Vector3 bagPoint, Vector3 bagFacing)
        {
            CameraDirector.Show("CamBag");
            yield return CutsceneDirector.Walk(cast.StudentMover, bagPoint, 2.4f);
            cast.StudentMover.Stop();
            cast.Student.LookAtImmediate(bagFacing);
            yield return CutsceneDirector.LookAt(cast.Trainer, cast.Student.transform.position, 0.6f);
            yield return Line("Тренер", "Остановись. Тебя приглашают на первый бой, ты должен показать себя.", AudioManager.Slots.DialogueTrainer);
            yield return CutsceneDirector.Act(cast.Student, AnimNames.Hit, 0.7f);
            yield return Line(cast.StudentName, "Меня? На бой? Я готов, тренер. Поехали.", AudioManager.Slots.DialogueStudent);
        }

        /// <summary>Уход из зала: ученик и тренер идут к выходу вместе.</summary>
        public static IEnumerator LeaveGym(StoryCast cast, Vector3 exit)
        {
            CameraDirector.Show("CamBag");
            if (cast.StudentMover != null) cast.StudentMover.MoveTo(exit, 2.6f);
            yield return WalkTrainer(cast.Trainer, exit + new Vector3(0.9f, 0f, 0f), 2.6f);
            yield return CutsceneDirector.WaitUntil(() => cast.StudentMover == null || cast.StudentMover.HasArrived, 10f);
            CameraDirector.ResetToPlayer();
        }

        /// <summary>Новый новичок заходит в зал через дверь и подходит к месту ожидания.</summary>
        public static IEnumerator NewcomerArrival(CharacterRig newcomer, CharacterMover mover, Vector3 waitPoint)
        {
            CameraDirector.Show("CamRecruit");
            yield return CutsceneDirector.Walk(mover, waitPoint, 1.8f);
            yield return CutsceneDirector.LookAt(newcomer, waitPoint + Vector3.forward, 0.4f);
            CameraDirector.ResetToPlayer();
        }

        /// <summary>Победа: тренер выбегает на ринг и обнимает ученика.</summary>
        public static IEnumerator WinHug(StoryCast cast, Vector3 ringEntry, Action onHug)
        {
            CameraDirector.Show("CamHug");
            yield return WalkTrainer(cast.Trainer, ringEntry, 4.2f);
            cast.Trainer.LookAtImmediate(cast.Student.transform.position);
            cast.Student.LookAtImmediate(cast.Trainer.transform.position);
            cast.Trainer.Play(AnimNames.Celebrate, 1.6f);
            cast.Student.Play(AnimNames.Celebrate, 1.6f);
            yield return Line("Тренер", "Ты справился! Слышишь, как кричит зал? Это твой вечер!", AudioManager.Slots.DialogueTrainer);
            onHug?.Invoke();
            cast.Trainer.Play(AnimNames.Hug, 3.2f);
            yield return CutsceneDirector.Act(cast.Student, AnimNames.Hug, 3.2f);
            yield return Line(cast.StudentName, "Тренер, мы сделали это вместе!", AudioManager.Slots.DialogueStudent);
            CameraDirector.Show("CamRing");
            yield return CutsceneDirector.Wait(0.8f);
        }

        /// <summary>Поражение: тренер опускает голову, ученик садится рядом. Текст зависит от способа поражения.</summary>
        public static IEnumerator LossScene(StoryCast cast, string method, Action onSad)
        {
            CameraDirector.Show("CamLoss");
            cast.Student.Play(AnimNames.Sad, 2.6f);
            yield return WalkTrainer(cast.Trainer, cast.Student.transform.position + cast.Student.transform.forward * -1.2f, 3.4f);
            cast.Trainer.LookAtImmediate(cast.Student.transform.position);
            cast.Trainer.Play(AnimNames.Sad, 2.6f);
            onSad?.Invoke();
            yield return Line(cast.StudentName, method == "НО"
                ? "Я подвёл вас, тренер. Я не смог подняться."
                : "Я подвёл вас, тренер. Судьи решили не в мою пользу.",
                AudioManager.Slots.DialogueStudent);
            yield return Line("Тренер", "Ты вышел на ринг. Этого не отнять. Завтра будем работать.", AudioManager.Slots.DialogueTrainer);
            CameraDirector.ResetToPlayer();
        }

        /// <summary>Чемпионский пояс: тренер надевает пояс ученику, затем кадр на память.</summary>
        public static IEnumerator Championship(StoryCast cast, Action<string> onPhoto)
        {
            CameraDirector.Show("CamBelt");
            yield return WalkTrainer(cast.Trainer, cast.Student.transform.position + cast.Student.transform.forward * 1.0f, 2.6f);
            cast.Trainer.LookAtImmediate(cast.Student.transform.position);
            cast.Student.LookAtImmediate(cast.Trainer.transform.position);
            cast.Trainer.Play(AnimNames.Belt, 2.4f);
            yield return CutsceneDirector.Wait(1.2f);
            yield return Line("Тренер", "Ты добился своего. Твое время идти к вершине, а я пойду учить другого.", AudioManager.Slots.DialogueTrainer);
            yield return Line(cast.StudentName, "Это было самое запоминающееся время, тренер.", AudioManager.Slots.DialogueStudent);
            CameraDirector.Show("CamPhoto");
            yield return CutsceneDirector.Wait(0.6f);
            yield return CutsceneDirector.Snapshot("Чемпион", onPhoto);
            CameraDirector.ResetToPlayer();
        }
    }
}
