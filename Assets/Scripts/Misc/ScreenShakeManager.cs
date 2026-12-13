using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class ScreenShakeManager : Singleton<ScreenShakeManager>
{
    private CinemachineImpulseSource source;

    protected override void Awake()
    {
        base.Awake();

        source = GetComponent<CinemachineImpulseSource>();
    }

    public void ShakeScreen()
    {
        if (!Cinderport.HarborSettings.Shake) return;
        var world = Cinderport.HarborWorld.Current;
        if (world && world.area >= 0) world.Jolt();
        else if (source != null) source.GenerateImpulse();
    }
}
