using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaEntrance : MonoBehaviour
{
    [SerializeField] private string transitionName;

    private void Start()
    {
        if (SceneManagement.Instance && PlayerController.Instance &&
            transitionName == SceneManagement.Instance.SceneTransitionName)
        {
            PlayerController.Instance.transform.position = this.transform.position;
            if (CameraController.Instance) CameraController.Instance.SetPlayerCameraFollow();
            if (UIFade.Instance) UIFade.Instance.FadeToClear();
        }
    }
}
