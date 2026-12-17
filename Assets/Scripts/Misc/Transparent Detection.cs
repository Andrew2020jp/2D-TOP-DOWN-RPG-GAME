using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TransparentDetection : MonoBehaviour
{
    [Range(0, 1)]
    [SerializeField] private float transparencyAmount = 0.8f;
    [SerializeField] private float fadeTime = .4f;

    private SpriteRenderer spriteRenderer;
    private Tilemap tilemap;
    private float canopyAlpha;
    private Coroutine canopyFade;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        tilemap = GetComponent<Tilemap>();
        if (tilemap) canopyAlpha = tilemap.color.a;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.GetComponent<PlayerController>())
        {
            if (spriteRenderer)
            {
                StartCoroutine(FadeRoutine(spriteRenderer, fadeTime, spriteRenderer.color.a, transparencyAmount));
            }
            else if (tilemap)
            {
                FadeCanopy(Mathf.Min(canopyAlpha, transparencyAmount));
            }
        }
    }


    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.GetComponent<PlayerController>())
        {
            if (spriteRenderer)
            {
                // StartCoroutine(FadeRoutine(spriteRenderer, fadeTime, spriteRenderer.color.a, 1f)); BEFORE
                if (gameObject.activeInHierarchy)//AFTER
                {
                    StartCoroutine(FadeRoutine(spriteRenderer, fadeTime, spriteRenderer.color.a, 1f));
                }
            }
            else if (tilemap)
            {
                if (gameObject.activeInHierarchy)
                {
                    FadeCanopy(canopyAlpha);
                }
            }
        }
    }


    private IEnumerator FadeRoutine(SpriteRenderer spriteRenderer, float fadeTime, float startValue, float targetTransparency)
    {
        float elapsedTime = 0;
        while (elapsedTime < fadeTime) 
        {
            elapsedTime += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startValue, targetTransparency, elapsedTime / fadeTime);
            spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, newAlpha);
            yield return null;
        }   
    }

    // The covered paths in Old Crossing are visible through the trees at rest.
    // Backtracking during a fade should restore the authored opacity exactly.
    private void FadeCanopy(float target)
    {
        if (canopyFade != null) StopCoroutine(canopyFade);
        canopyFade = StartCoroutine(FadeCanopyRoutine(tilemap.color.a, target));
    }

    private IEnumerator FadeCanopyRoutine(float startValue, float targetTransparency)
    {
        float elapsedTime = 0;
        while (true)
        {
            elapsedTime += Time.deltaTime;
            var tint = tilemap.color;
            tint.a = elapsedTime >= fadeTime ? targetTransparency :
                Mathf.Lerp(startValue, targetTransparency, elapsedTime / fadeTime);
            tilemap.color = tint;
            if (elapsedTime >= fadeTime) yield break;
            yield return null;
        }
    }
}
