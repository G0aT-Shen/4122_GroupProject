using System.Linq;
using UnityEngine;

namespace Whisper.Tests.PlayMode
{
    internal static class CanvasTestQueries
    {
        public static T Q<T>(this RectTransform root, string name) where T : Component =>
            root.GetComponentsInChildren<T>(true).FirstOrDefault(component => component.name == name);
    }
}
