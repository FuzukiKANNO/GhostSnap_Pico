using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using TMPro;

public class PhotoEvaluator : MonoBehaviour
{
    public Camera captureCamera;

    public List<PhotoScore> photos =
        new List<PhotoScore>();

    public TMP_Text scoreText;

    public GhostFadeAppear ghostFadeAppear;

    public float multi = 1000;


    // 内部計算用クラス
    private class AnimalScore
    {
        public AnimalSubject animal;

        public float score;

        public float centerScore;

        public float sizeScore;

        public float faceScore;

        public float rarityScore;
    }


    public void EvaluatePhoto(Texture2D capturedImage)
    {
        var animals =
        FindAnimalsInFrame();

        if (animals.Count == 0)
        {
            Debug.Log("No animals detected");

            scoreText.text =
            "No Subject";

            return;
        }

        var scoredAnimals =
        ScoreAnimals(animals);


        var mainAnimal =
        scoredAnimals
        .OrderByDescending(a => a.score)
        .First();


        float subBonus = 0f;

        foreach (var animal in scoredAnimals)
        {
            if (animal != mainAnimal)
            {
                subBonus +=
                animal.score * 0.2f;
            }
        }


        float photoScore =
        mainAnimal.score + subBonus;


        SavePhotoScore(
        capturedImage,
        mainAnimal,
        photoScore,
        subBonus
        );


        Debug.Log("PHOTO SCORE = " +
        photoScore);


        scoreText.text =
        $"Score : {photoScore:F0}";
    }


    List<AnimalSubject>
    FindAnimalsInFrame()
    {
        AnimalSubject[] allAnimals =
        FindObjectsByType<AnimalSubject>(
        FindObjectsSortMode.None);


        List<AnimalSubject> visibleAnimals =
        new List<AnimalSubject>();


        foreach (var animal in allAnimals)
        {
            Vector3 pos =
            captureCamera
            .WorldToViewportPoint(
            animal.transform.position
            );


            if (pos.z > 0 &&
                pos.x > 0 &&
                pos.x < 1 &&
                pos.y > 0 &&
                pos.y < 1)
            {
                GhostFadeAppear ghost = animal.GetComponent<GhostFadeAppear>();
                if (ghost != null && ghost.isVisible)
                {
                    visibleAnimals.Add(animal);
                }
                else if(ghost == null)
                {
                    visibleAnimals.Add(animal);
                }
            }
        }

        return visibleAnimals;
    }


    List<AnimalScore>
    ScoreAnimals(
    List<AnimalSubject> animals
    )
    {
        List<AnimalScore> results =
        new List<AnimalScore>();

        foreach (var animal in animals)
        {
            float center =
            Mathf.Floor(CalculateCenterScore(animal) * multi);

            float size =
            Mathf.Floor(CalculateSizeScore(animal) * multi);

            float face =
            Mathf.Floor(CalculateFacingScore(animal) * multi);

            float total =
            center + size + face;

            total =
            Mathf.Floor(
            total *
            animal.rarityScore
            );


            results.Add(
            new AnimalScore()
            {
                animal = animal,
                score = total,
                centerScore = center,
                sizeScore = size,
                faceScore = face,
                rarityScore = animal.rarityScore
            });
        }

        return results;
    }


    float CalculateCenterScore(AnimalSubject animal)
    {
        Vector3 screenPos =
        captureCamera
        .WorldToScreenPoint(
        animal.transform.position
        );


        Vector2 center =
        new Vector2(
        Screen.width / 2,
        Screen.height / 2
        );


        float dist =
        Vector2.Distance(
        screenPos,
        center
        );


        float maxDist =
        Vector2.Distance(
        Vector2.zero,
        center
        );


        return 1f -
        dist / maxDist;
    }


    float CalculateSizeScore(AnimalSubject animal)
    {
        Renderer r =
        animal.GetComponent<Renderer>();

        if (r == null)
            return 0;


        Bounds b =
        r.bounds;


        Vector3[] corners =
        new Vector3[8]
        {
            new Vector3(b.min.x, b.min.y, b.min.z),
            new Vector3(b.max.x, b.min.y, b.min.z),
            new Vector3(b.min.x, b.max.y, b.min.z),
            new Vector3(b.max.x, b.max.y, b.min.z),

            new Vector3(b.min.x, b.min.y, b.max.z),
            new Vector3(b.max.x, b.min.y, b.max.z),
            new Vector3(b.min.x, b.max.y, b.max.z),
            new Vector3(b.max.x, b.max.y, b.max.z)
        };


        float minX =
        float.MaxValue;

        float maxX =
        float.MinValue;

        float minY =
        float.MaxValue;

        float maxY =
        float.MinValue;


        foreach (var corner in corners)
        {
            Vector3 screen =
            captureCamera
            .WorldToScreenPoint(
            corner
            );


            minX =
            Mathf.Min(minX,
            screen.x);

            maxX =
            Mathf.Max(maxX,
            screen.x);

            minY =
            Mathf.Min(minY,
            screen.y);

            maxY =
            Mathf.Max(maxY,
            screen.y);
        }


        float width =
        maxX - minX;

        float height =
        maxY - minY;


        float area =
        width * height;


        float screenArea =
        Screen.width *
        Screen.height;


        float ratio =
        area / screenArea;


        float ideal =
        0.25f;


        float score =
        1f - Mathf.Abs(ratio - ideal) / ideal;


        return Mathf.Clamp01(score);
    }


    float CalculateFacingScore(
    AnimalSubject animal
    )
    {
        Vector3 forward =
        animal.transform.forward;


        Vector3 toCamera =
        captureCamera.transform.position -
        animal.transform.position;


        float dot =
        Vector3.Dot(
        forward.normalized,
        toCamera.normalized
        );


        return Mathf.Clamp01(dot);
    }


    void SavePhotoScore(
    Texture2D image,
    AnimalScore mainAnimal,
    float photoScore,
    float subBonus
    )
    {
        PhotoScore p =
        new PhotoScore();

        p.image =
        image;

        p.mainAnimalName =
        mainAnimal.animal.animalName;

        p.totalScore =
        photoScore;

        p.centerScore =
        mainAnimal.centerScore;

        p.sizeScore =
        mainAnimal.sizeScore;

        p.faceScore =
        mainAnimal.faceScore;

        p.rarityScore =
        mainAnimal.rarityScore;
        
        p.subBonus = subBonus;

        photos.Add(p);
    }


    public PhotoScore
    GetBestShot()
    {
        if (photos.Count == 0)
            return null;


        return photos
        .OrderByDescending(
        p => p.totalScore
        )
        .First();
    }
}