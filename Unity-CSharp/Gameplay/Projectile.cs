using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Input = InputWrapper; 

public abstract class Projectile : MonoBehaviour
{
    [HideInInspector] public int ownerID;
    [HideInInspector] public int projID;

    public abstract void ParticleEffect(int type, Vector3 position, Quaternion rotation);
}