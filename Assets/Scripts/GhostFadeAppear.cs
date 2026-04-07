using UnityEngine;
using System.Collections;

public class GhostFadeAppear : MonoBehaviour
{
    public float fadeDuration = 2f;
    public float visibleTime = 4f;
    public float hiddenTime = 3f;

    Renderer[] renderers;
    Collider[] colliders;
    AnimalSubject subject;
    Material material;
    public bool isVisible = true;

    void Start()
    {
        renderers =
        GetComponentsInChildren<Renderer>();
        colliders =
        GetComponentsInChildren<Collider>();
        subject =
        GetComponent<AnimalSubject>();
        material = 
        GetComponent<Renderer>().material;

        StartCoroutine(FadeLoop());
    }


    IEnumerator FadeLoop()
    {
        while (true)
        {
            yield return FadeIn();

            yield return
            new WaitForSeconds(
            visibleTime
            );

            yield return FadeOut();

            yield return
            new WaitForSeconds(hiddenTime);
        }
    }


    IEnumerator FadeOut()
    {
        float t = 1f;


        while (t > 0f)
        {
            t -= Time.deltaTime;

            material.SetFloat("_Dissolve", t);

            yield return null;
        }
        EnableSubject(false);
        isVisible = false;
    }

    IEnumerator FadeIn()
    {
        float t = 0f;

        EnableSubject(true);
        isVisible = true;
        while (t < 1f)
        {
            t += Time.deltaTime;

            material.SetFloat("_Dissolve", t);

            yield return null;
        }
    }
    void EnableSubject(bool enable)
    {
        foreach (var c in colliders)
        {
            c.enabled =
            enable;
        }

        if (subject != null)
        {
            subject.enabled =
            enable;
        }
    }
}