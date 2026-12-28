using System;
using UnityEngine;

namespace NewYearHustle
{
    public sealed class TutorialInputCover : MonoBehaviour, ICanvasRaycastFilter
    {
        private RectTransform[] allowed = Array.Empty<RectTransform>();

        internal void Allow(params RectTransform[] targets) => allowed = targets;

        public bool IsRaycastLocationValid(Vector2 pointer, Camera camera)
        {
            foreach (RectTransform target in allowed)
            {
                if (target != null && target.gameObject.activeInHierarchy
                    && RectTransformUtility.RectangleContainsScreenPoint(target, pointer, camera))
                    return false;
            }

            return true;
        }
    }
}
