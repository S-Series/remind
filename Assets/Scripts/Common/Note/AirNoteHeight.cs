using System;
using UnityEngine;

public static class AirNoteHeight
{
    public static float BodyLocalZ(int value)
    {
        if (value < 0 || value > 99) throw new ArgumentOutOfRangeException(nameof(value));
        return -0.75f - 8f * value / 99f;
    }

    public static void Apply(GameObject note, int value)
    {
        Transform body = note ? note.transform.Find("Body") : null;
        if (!body) return;
        Vector3 position = body.localPosition;
        position.z = BodyLocalZ(value);
        body.localPosition = position;
    }
}
