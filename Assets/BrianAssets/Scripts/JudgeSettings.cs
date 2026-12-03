using System;
using System.IO;
using UnityEngine;

namespace BrianRhythm
{
    [Serializable]
    public class JudgeSettings
    {
        public float perfectWindow = 0.033f;
        public float greatWindow = 0.067f;
        public float goodWindow = 0.1f;
        public float missWindow = 0.15f;
        public float holdReleaseWindow = 0.25f;
        public float slideWindow = 0.1f;
        public float pressAngle = 50f;
        public float minPressSpeed = 0.4f;
        public bool neighbourLeniency = true;
        public float edgePadding = 0.05f;
        public float slideHeight = 0.07f;
        public float repressLift = 0.07f;
        public float doublePressLockout = 0.06f;

        static JudgeSettings current;
        static string SavePath => Path.Combine(Application.persistentDataPath, "judge.json");

        public static JudgeSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = new JudgeSettings();
                    if (File.Exists(SavePath)) JsonUtility.FromJsonOverwrite(File.ReadAllText(SavePath), current);
                }
                return current;
            }
        }

        public static void Save()
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(Current, true));
        }
    }
}
