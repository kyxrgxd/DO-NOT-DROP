using UnityEngine;

namespace Depot
{
    // Open microphone requires explicit consent on every launch.
    internal sealed class ClientOptions
    {
        public float sensitivity = PlayerPrefs.GetFloat("Look", .105f);
        public float volume = PlayerPrefs.GetFloat("Volume", .68f);
        public float ambience = PlayerPrefs.GetFloat("Ambient", .52f);
        public float chatGain = PlayerPrefs.GetFloat("ChatGain", .82f);
        public int talkMode = Mathf.Clamp(PlayerPrefs.GetInt("TalkMode", 1), 0, 1);
        public bool playIntro = PlayerPrefs.GetInt("ShowIntro", 1) != 0;

        public bool invertY = PlayerPrefs.GetInt("InvertY", 0) != 0;
        public float fieldOfView, headBob;
        public int frameLimit;

        public ClientOptions(ShiftSettings defaults)
        {
            fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat("FieldOfView", defaults.fieldOfView), 50, 100);
            headBob = Mathf.Clamp(PlayerPrefs.GetFloat("HeadBob", defaults.headBob), 0, 1.5f);
            frameLimit = Mathf.Clamp(PlayerPrefs.GetInt("FrameLimit", defaults.frameLimit), 30, 240);
        }

        public void ResetAudio()
        {
            volume = .68f;
            ambience = .52f;
            chatGain = .82f;
            talkMode = 1;
        }

        public void ResetCamera(ShiftSettings defaults)
        {
            fieldOfView = defaults.fieldOfView;
            headBob = defaults.headBob;
            sensitivity = .105f;
            invertY = false;
        }

        public void Save()
        {
            PlayerPrefs.SetFloat("Volume", volume);
            PlayerPrefs.SetFloat("Look", sensitivity);
            PlayerPrefs.SetFloat("Ambient", ambience);
            PlayerPrefs.SetFloat("ChatGain", chatGain);
            PlayerPrefs.SetInt("TalkMode", Mathf.Min(1, talkMode));
            PlayerPrefs.SetInt("ShowIntro", playIntro ? 1 : 0);
            PlayerPrefs.SetFloat("FieldOfView", fieldOfView);
            PlayerPrefs.SetFloat("HeadBob", headBob);
            PlayerPrefs.SetInt("FrameLimit", frameLimit);
            PlayerPrefs.SetInt("InvertY", invertY ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
