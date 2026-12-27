using System.Collections;
using TMPro;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Core;
using SasTeam.Cutscene;
using SasTeam.Data;
using SasTeam.UI;

namespace SasTeam.Post
{
    /// <summary>
    /// Сцена самолёта: перелёт на бой или домой. Текст зависит от причины перелёта (SceneFlow.Reason).
    /// Пропуск по клавише Space или Enter. По окончании загружает SceneFlow.Destination.
    /// </summary>
    public class AirplaneController : MonoBehaviour
    {
        /// <summary>Имена якорей самолёта.</summary>
        public static class Names
        {
            public const string SeatTrainer = "Seat_Trainer";
            public const string SeatStudent = "Seat_Student";
            public const string Clouds = "Clouds";
        }

        private const float FlightSeconds = 14f;
        private float flightTime;
        private bool leaving;
        private Transform clouds;
        private TextMeshProUGUI caption;
        private TextMeshProUGUI hint;

        private void Start()
        {
            GameManager g = GameManager.Instance;
            BuildUi();
            if (g.Save == null) g.LoadGame();
            SpawnPassengers(g);
            clouds = GameObject.Find(Names.Clouds)?.transform;
            AudioManager.Instance?.PlayMusic(AudioManager.Slots.AmbientGym, 1.2f);
            AudioManager.Instance?.PlaySfx(AudioManager.Slots.Plane, 0.8f);
            CameraDirector.Show("CamPlane");
            caption.text = CaptionFor(SceneFlow.Reason);
            StartCoroutine(Narration());
        }

        private void Update()
        {
            if (leaving) return;
            flightTime += Time.deltaTime;
            if (clouds != null) clouds.Translate(Vector3.left * 2.5f * Time.deltaTime, Space.Self);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
            {
                Land();
                return;
            }
            if (flightTime >= FlightSeconds) Land();
        }

        /// <summary>Текст над кадром для причины перелёта.</summary>
        public static string CaptionFor(string reason)
        {
            switch (reason)
            {
                case "fight": return "Летим на бой. Соперник уже ждёт вас на ринге.";
                case "home": return "Летим домой. Завтра новая работа.";
                default: return "Летим.";
            }
        }

        private IEnumerator Narration()
        {
            yield return CutsceneDirector.Wait(4f);
            if (SceneFlow.Reason == "fight")
            {
                yield return CutsceneDirector.Say("Тренер", "Ну что, готов? Дыши ровно.", 3f, AudioManager.Slots.DialogueTrainer);
            }
            else
            {
                yield return CutsceneDirector.Say("Тренер", "Сегодня ты дрался достойно. Отдыхай.", 3f, AudioManager.Slots.DialogueTrainer);
            }
        }

        private void Land()
        {
            if (leaving) return;
            leaving = true;
            GameManager g = GameManager.Instance;
            string destination = string.IsNullOrEmpty(SceneFlow.Destination) ? g.Config.GymScene : SceneFlow.Destination;
            g.LoadScene(destination, OnArrived);
        }

        private void OnArrived()
        {
            SceneFlow.Destination = "";
            SceneFlow.Reason = "";
        }

        private void SpawnPassengers(GameManager g)
        {
            GameSave save = g.Save;
            GameConfig config = g.Config;
            GameObject seatT = GameObject.Find(Names.SeatTrainer);
            GameObject seatS = GameObject.Find(Names.SeatStudent);
            if (seatT != null)
            {
                CharacterFactory.Spawn(config.TrainerPrefab, "Trainer", seatT.transform.position, seatT.transform.eulerAngles.y, NameGenerator.TrainerAppearance());
            }
            if (seatS != null && save.Student != null)
            {
                CharacterRig student = CharacterFactory.Spawn(config.StudentPrefab, "Student", seatS.transform.position, seatS.transform.eulerAngles.y, save.Student.Appearance);
                student?.Play(AnimNames.Idle, 0.1f);
            }
        }

        private void BuildUi()
        {
            Canvas canvas = UiKit.CreateCanvas("AirplaneCanvas", 100);
            RectTransform bar = UiKit.Place(canvas.transform, "CaptionBar", UiKit.Panel, new Vector2(0.5f, 0f), new Vector2(1200f, 110f), new Vector2(0f, 60f));
            caption = UiKit.Paragraph(bar, "Caption", "", 32f, UiKit.White, new Vector2(0.5f, 0.5f), new Vector2(1140f, 90f), Vector2.zero);
            caption.alignment = TextAlignmentOptions.Center;
            hint = UiKit.LabelAt(canvas.transform, "Hint", "Space — пропустить", 22f, UiKit.Grey, TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(400f, 36f), new Vector2(-24f, -20f));
        }
    }
}
