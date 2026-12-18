using UnityEngine;

namespace Depot
{
    [CreateAssetMenu(menuName = "DO NOT DROP/Shift settings")]
    public sealed class ShiftSettings : ScriptableObject
    {
        [Header("Правила ведущего")]
        [Range(30, 1800)] public int seconds = 360;
        [Range(1, 6)] public int quota = 4;
        [Tooltip("Использовать номер из Station Preview для каждой смены.")]
        public bool lockPreviewSeed;

        [Header("Обратный вызов")]
        [Range(60, 1800)] public int callSeconds = 420;
        [Range(1, 6)] public int callQuota = 2;

        [Header("Живой багаж")]
        [Range(60, 1800)] public int livingSeconds = 450;
        [Range(1, 6)] public int livingQuota = 2;

        [Header("Обратный рейс")]
        [Range(60, 1800)] public int returnSeconds = 390;

        [Header("Переправа")]
        [Range(60, 1800)] public int harbourSeconds = 390;

        [Header("Засветка")]
        [Range(60, 1800)] public int cinemaSeconds = 420;

        public int Duration(Contract job) => job switch
        {
            Contract.Call => callSeconds,
            Contract.Living => livingSeconds,
            Contract.Return => returnSeconds,
            Contract.Harbour => harbourSeconds,
            Contract.Cinema => cinemaSeconds,
            _ => seconds
        };

        public int Quota(Contract job) => job switch
        {
            Contract.Call => callQuota,
            Contract.Living => livingQuota,
            Contract.Return => 1,
            Contract.Harbour or Contract.Cinema => 2,
            _ => quota
        };

        [Header("Вид от первого лица")]
        [Range(50, 100)] public float fieldOfView = 72;
        [Range(0, 1.5f)] public float headBob = 1;
        [Range(30, 240)] public int frameLimit = 100;
    }
}
