using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Enable the supplied subtle Bloom on the active game camera.</summary>
[DisallowMultipleComponent]
public sealed class CelestialFrameV3Look : MonoBehaviour
{
    public bool enableCameraPostProcessing=true;
    void Start()
    {
        if(!enableCameraPostProcessing)return;
        var camera=Camera.main;
        if(camera==null)
            foreach(var candidate in Camera.allCameras)
                if(candidate.enabled && candidate.cameraType==CameraType.Game){camera=candidate;break;}
        if(camera==null)return;
        camera.allowHDR=true;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
    }
}
