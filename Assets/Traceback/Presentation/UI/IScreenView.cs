using System.Collections.Generic;
using Traceback.Core;
using UnityEngine;

namespace Traceback.Presentation
{
    public interface IScreenView
    {
        // Created by Build, stretched over the parent.
        RectTransform Root { get; }

        void Build(UiContext ctx, RectTransform parent);

        void Render(RunState state, IReadOnlyList<GameEvent> events);

        void Relocalize(RunState state);
    }
}
