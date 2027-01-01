using UnityEngine;

namespace Dawn
{
    /// <summary>채팅창과, 정해진 말을 치면 화면을 덮는 그림.</summary>
    [CreateAssetMenu(menuName = "Dawn/Chat Settings")]
    public sealed class ChatSettings : ScriptableObject
    {
        [Min(1)] public int maxLength = 40;
        [Min(0), Tooltip("보낸 말이 화면에 남아 있는 시간 (초)")] public float messageTime = 4;

        [Header("비밀 그림")]
        public string secretWord = "523";
        public Texture2D secretImage;
        [ColorUsage(false), Tooltip("그림 양옆을 채우는 색")] public Color secretBackground = Color.white;
        [Min(0.1f), Tooltip("그림을 띄워 두는 시간 (초)")] public float secretTime = 10;
    }
}
