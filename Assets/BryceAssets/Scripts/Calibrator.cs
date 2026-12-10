using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Calibrator : MonoBehaviour
{
    const double tempo = 60;
    public AudioSource click;
    public InputActionReference calibrateButton;
    double nextTime;
    double currentTime;
    double expectedTime;
    int leadIn = 4;
    int calibrationBeats = 12;
    int beats;
    double dspAtFrame, realAtFrame;

    double offsetSum = 0.0;
    bool calibrating = false;

    private void UserInput(InputAction.CallbackContext context)
    {
        double tapTime = dspAtFrame + (context.time - realAtFrame);
        double offset = tapTime - expectedTime;
        offsetSum += offset;
        Debug.Log(offset);
        expectedTime += 60.0 / tempo;
    }

    public void PrimeCalibration()
    {
        calibrateButton.action.performed += Calibrate;
        PopUp.LoadMenu("This will allow you to calibrate the delay so songs sound in sync on wireless headsets. You will hear 4 beats. After that, press A on each subsequent beat.\n\nPress A to begin.");
    }

    public void Calibrate(InputAction.CallbackContext context)
    {
        calibrateButton.action.performed -= Calibrate;
        beats = leadIn + calibrationBeats;        
        calibrateButton.action.Enable();
        calibrateButton.action.performed += UserInput;
        offsetSum = 0.0;
        currentTime = AudioSettings.dspTime + 0.1;
        nextTime = currentTime + 60.0 / tempo;
        expectedTime = nextTime + 60.0 / tempo * leadIn; // 4 beats before calibration starts
        calibrating = true;
    }

    void EndCalibrate()
    {
        calibrating = false;
        #if UNITY_EDITOR
            double latency = offsetSum / calibrationBeats - 0.1; //not necessarily the most precise, but controller adds consistently about 0.1 seconds of latency that should not be there. It is what it is.
        #else
            double latency = offsetSum / calibrationBeats - 0.05; //not necessarily the most precise, but controller adds consistently about 0.05 seconds of latency that should not be there. It is what it is.
        #endif
        Game.Instance.SetLatency(latency);
        PopUp.LoadMenu($"Calibration complete. Latency set to {latency}.\n\nPress A to close.");
        calibrateButton.action.performed -= UserInput;
    }

    void Update()
    {
        if (!calibrating) return;
        realAtFrame = Time.realtimeSinceStartupAsDouble;
        dspAtFrame = AudioSettings.dspTime;
        if (AudioSettings.dspTime > currentTime + click.clip.length)
        {
            if (beats < 0) 
            {
                EndCalibrate();
            }
            beats -= 1;
            if (beats >= 0)
            {
                click.PlayScheduled(nextTime);
                currentTime = nextTime;
                nextTime += 60.0 / tempo; // next time gets incremented to next beat.
            }
        }
    }
}
