using System;
using System.Collections.Generic;
using Traceback.Core;

namespace Traceback.Presentation
{
    public interface IUiHost
    {
        void ShowScreen(AppScreen screen, RunState state);

        void Render(RunState state, IReadOnlyList<GameEvent> events);

        void ShowConfirm(string titleKey, string bodyKey, Action onYes);

        void ShowError(string message, Action retry);

        void ShowToast(string message);

        void Relocalize();

        void ShowFatal(string message);
    }
}
