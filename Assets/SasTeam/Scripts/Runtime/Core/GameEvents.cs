using System;

namespace SasTeam.Core
{
    /// <summary>Шина событий игры — системы не зависят друг от друга напрямую.</summary>
    public static class GameEvents
    {
        // Состояние
        public static event Action OnGameLoaded;
        public static event Action OnGameSaved;
        public static event Action OnNewGameStarted;

        // Ученик
        public static event Action OnStudentChanged;
        public static event Action OnStatsChanged;
        public static event Action OnTrainingCompleted;
        public static event Action OnMoneyChanged;
        public static event Action OnPopularityChanged;
        public static event Action OnDayAdvanced;

        // Бой
        public static event Action OnFightStarted;
        public static event Action OnFightFinished;
        public static event Action OnRoundStarted;
        public static event Action OnRoundFinished;
        public static event Action OnKnockdown;

        // Мир
        public static event Action OnNewsAdded;
        public static event Action OnContractReceived;
        public static event Action OnContractUpdated;
        public static event Action OnLeagueTableChanged;

        // Интерфейс
        public static event Action OnComputerOpened;
        public static event Action OnComputerClosed;
        public static event Action OnCutsceneStarted;
        public static event Action OnCutsceneFinished;
        public static event Action OnHintsChanged;
        public static event Action OnPauseChanged;

        public static void RaiseGameLoaded() => OnGameLoaded?.Invoke();
        public static void RaiseGameSaved() => OnGameSaved?.Invoke();
        public static void RaiseNewGameStarted() => OnNewGameStarted?.Invoke();
        public static void RaiseStudentChanged() => OnStudentChanged?.Invoke();
        public static void RaiseStatsChanged() => OnStatsChanged?.Invoke();
        public static void RaiseTrainingCompleted() => OnTrainingCompleted?.Invoke();
        public static void RaiseMoneyChanged() => OnMoneyChanged?.Invoke();
        public static void RaisePopularityChanged() => OnPopularityChanged?.Invoke();
        public static void RaiseDayAdvanced() => OnDayAdvanced?.Invoke();
        public static void RaiseFightStarted() => OnFightStarted?.Invoke();
        public static void RaiseFightFinished() => OnFightFinished?.Invoke();
        public static void RaiseRoundStarted() => OnRoundStarted?.Invoke();
        public static void RaiseRoundFinished() => OnRoundFinished?.Invoke();
        public static void RaiseKnockdown() => OnKnockdown?.Invoke();
        public static void RaiseNewsAdded() => OnNewsAdded?.Invoke();
        public static void RaiseContractReceived() => OnContractReceived?.Invoke();
        public static void RaiseContractUpdated() => OnContractUpdated?.Invoke();
        public static void RaiseLeagueTableChanged() => OnLeagueTableChanged?.Invoke();
        public static void RaiseComputerOpened() => OnComputerOpened?.Invoke();
        public static void RaiseComputerClosed() => OnComputerClosed?.Invoke();
        public static void RaiseCutsceneStarted() => OnCutsceneStarted?.Invoke();
        public static void RaiseCutsceneFinished() => OnCutsceneFinished?.Invoke();
        public static void RaiseHintsChanged() => OnHintsChanged?.Invoke();
        public static void RaisePauseChanged() => OnPauseChanged?.Invoke();
    }
}
