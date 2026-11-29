using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ObjectState
{
    public string id;
    public string state;
}

[Serializable]
public class SaveData
{
    public const int CurrentVersion = 5;

    public int version = CurrentVersion;
    public string scene;

    public Vector3 playerPosition;
    public float playerYaw;
    public int health;
    public int ammo;

    public string[] items = new string[0];

    public List<string> collected = new List<string>();
    public List<ObjectState> objects = new List<ObjectState>();
}
