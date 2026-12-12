using System;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Unity.Mathematics;

public class BouquetManager : MonoBehaviour
{
    //FLOWER n PAPERS
    public static BouquetManager Instance { get; private set; }
    [SerializeField] private GameObject craftingTable;
    [SerializeField] private SpriteRenderer finalBouquetDisplay;
    [SerializeField] private GameObject dimBackground; //tambahkan ini
    [SerializeField] private List<BouquetRecipeData> bouquetRecipes;
    [SerializeField] private List<Transform> flowerSnapPoints;
    [SerializeField] private Transform paperSnapPoint;
    [SerializeField] private GameObject snapFlowerPrefab;
    [SerializeField] private GameObject snapPaperPrefab;
    [SerializeField] private Transform trashCanTarget;
    [SerializeField] private float throwDuration = 0.5f;
    private GameObject currentPaper;

    private Dictionary<Transform, SnapFlowerInstance> occupiedSnaps = new();

    //dictionary memasang antara snapflowerinstance dengan titiknya (transform)
    private int pointIndex = 0;

    //tombol tombol
    [SerializeField] private GameObject btnMake;
    [SerializeField] private GameObject btnConfirm;
    [SerializeField] private GameObject btnCancel;
    [SerializeField] private GameObject btnGive;
    [SerializeField] private GameObject btnThrow;

    private BouquetRecipeData currentReadyRecipe;
    private Vector3 initialBouquetPosition;

    public PaperData CurrentSelectedPaper { get; private set; }

    private void Start()
    {
        if (finalBouquetDisplay != null)
        {
            initialBouquetPosition = finalBouquetDisplay.transform.position;
        }
    }
    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void AddFlower(FlowerItem flower)
    {
        Transform freePoint = null;
        foreach (var point in flowerSnapPoints)
        {
            if (!occupiedSnaps.ContainsKey(point))
            {
                freePoint = point;
                break;
            }
        }

        if (freePoint == null)
        {
            Debug.Log("Slot is full");
            return;
        }

        GameObject instance = Instantiate(snapFlowerPrefab, freePoint.position, Quaternion.identity, freePoint);
        SnapFlowerInstance snapFlower = instance.GetComponent<SnapFlowerInstance>();

        Sprite singleSprite = flower.Data.SingleFlowerSprite != null
            ? flower.Data.SingleFlowerSprite
            : flower.Data.FlowerSprite;

        snapFlower.Initialize(flower, freePoint, singleSprite);
        occupiedSnaps[freePoint] = snapFlower;
    }

    public void RemoveFromSnapPoint(Transform point)
    {
        if (occupiedSnaps.ContainsKey(point))
        {
            occupiedSnaps.Remove(point);
        }
    }

    public void SelectPaper(PaperItem paper)
    {
        if (currentPaper != null)
        {
            Destroy(currentPaper);
        }

        currentPaper = Instantiate(snapPaperPrefab, paperSnapPoint.position, Quaternion.identity, paperSnapPoint);
        SnapPaperInstance snapPaper = currentPaper.GetComponent<SnapPaperInstance>();
        snapPaper.Initialize(paper.PData.SnapSprite);
        CurrentSelectedPaper = paper.PData;
    }

    public void RemoveCurrentPaper()
    {
        if (currentPaper != null) Destroy(currentPaper);
        currentPaper = null;
        CurrentSelectedPaper = null;
    }

    public void ConvertToFinalAsset()
    {
        BouquetRecipeData matchedRecipe = FindMatchingRecipe();
        if (matchedRecipe != null)
        {
            currentReadyRecipe = matchedRecipe;
            craftingTable.SetActive(false);
            if (dimBackground != null)
            {
                dimBackground.SetActive(true);
            }

            finalBouquetDisplay.transform.position = initialBouquetPosition;
            
            finalBouquetDisplay.sprite = matchedRecipe.FinalBouquetSprite;
            SpriteScaleUtility.AdjustScale(finalBouquetDisplay.transform, matchedRecipe.FinalBouquetSprite, 6f);
            finalBouquetDisplay.gameObject.SetActive(true);

            btnMake.SetActive(false);
            btnConfirm.SetActive(true);
            btnCancel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("No matching recipe found");
        }
    }

    public void CancelBouquet()
    {
        currentReadyRecipe = null;
        if (dimBackground != null)
        {
            dimBackground.SetActive(false);
        }

        finalBouquetDisplay.gameObject.SetActive(false);
        craftingTable.SetActive(true);
        btnConfirm.SetActive(false);
        btnCancel.SetActive(false);
        btnMake.SetActive(true);
    }

    public void ConfirmBouquet()
    {
        if (dimBackground != null)
        {
            dimBackground.SetActive(false);
        }
        ClearCraftingTable();
        SpriteScaleUtility.AdjustScale(finalBouquetDisplay.transform, finalBouquetDisplay.sprite, 2f);
        finalBouquetDisplay.sortingOrder = 1;
        
        btnConfirm.SetActive(false);
        btnCancel.SetActive(false);
        btnGive.SetActive(true);
        btnThrow.SetActive(true);
    }

    public void GiveBouquet()
    {
        if (currentReadyRecipe != null)
        {
            btnGive.SetActive(false);
            btnThrow.SetActive(false);
            OrderManager.Instance.SubmitOrder(currentReadyRecipe, 
                finalBouquetDisplay.transform, OnBouquetAccepted, OnBouquetRejected);
        }
    }

    private void OnBouquetAccepted()
    {
        currentReadyRecipe = null;
        craftingTable.SetActive(true);
        btnMake.SetActive(true);
    }

    private void OnBouquetRejected()
    {
        btnGive.SetActive(true);
        btnThrow.SetActive(true);
        
    }
    
    public void ThrowBouquet()
    {
        btnGive.SetActive(false);
        btnThrow.SetActive(false);
        btnMake.SetActive(false);

        if (trashCanTarget != null)
        {
            StartCoroutine(ThrowAnimation());
        }
        else
        {
            FinishThrow();
        }

    }

    private IEnumerator ThrowAnimation()
    {
        Vector3 startPos = finalBouquetDisplay.transform.position;
        Vector3 targetPos = trashCanTarget.transform.position;
        Vector3 startScale = finalBouquetDisplay.transform.localScale;
        float elapsed = 0f;
        while (elapsed < throwDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / throwDuration;
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * 1.5f;
            finalBouquetDisplay.transform.position = currentPos;
            finalBouquetDisplay.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            finalBouquetDisplay.transform.Rotate(0f, 0f,360f * Time.deltaTime);
            yield return 0;
        }
        FinishThrow();
    }

    private void FinishThrow()
    {
        currentReadyRecipe = null;
        finalBouquetDisplay.gameObject.SetActive(false);
        finalBouquetDisplay.transform.position = initialBouquetPosition;
        finalBouquetDisplay.transform.rotation = Quaternion.identity;
        btnMake.SetActive(true);
    }
    
    private void ClearCraftingTable()
    {
        foreach (var snap in occupiedSnaps.Values)
        {
            if(snap != null)Destroy(snap.gameObject);
        }

        occupiedSnaps.Clear();
        RemoveCurrentPaper();
    }

private BouquetRecipeData FindMatchingRecipe()
    {
        if (CurrentSelectedPaper == null) return null;
        List<FlowerData> placedFlowers = new List<FlowerData>();
        foreach (var snap in occupiedSnaps.Values)
        {
            placedFlowers.Add(snap.FData);
        }

        if (placedFlowers.Count == 0) return null;
        
        foreach (BouquetRecipeData recipe in bouquetRecipes)
        {
            if (recipe.RequiredPaper != CurrentSelectedPaper) continue;

            if (recipe.RequiredFlowers.Count == 0) continue;
            
            //cek apakah semua bunga di meja jenisnya sama
            bool placedAllSame = true;
            FlowerData firstPlacedFlower = placedFlowers[0];
            foreach (var flower in placedFlowers)
            {
                if (flower != firstPlacedFlower)
                {
                    placedAllSame = false;
                    break;
                }
            }
            
            bool recipeAllSame = true;
            foreach (var flower in recipe.RequiredFlowers)
            {
                if (flower != firstPlacedFlower)
                {
                    recipeAllSame = false;
                    break;
                }
            }

            if (placedAllSame && recipeAllSame)
            {
                return recipe;
            }
            
            if (recipe.RequiredFlowers.Count != placedFlowers.Count) continue;
            
            List<FlowerData> tempRequired = new List<FlowerData>(recipe.RequiredFlowers);
            bool isMatch = true;

            foreach (FlowerData placed in placedFlowers)
            {
                if (tempRequired.Contains(placed))
                {
                    tempRequired.Remove(placed);
                }
                else
                {
                    isMatch = false;
                    break;
                }
            }

            if (isMatch && tempRequired.Count == 0)
            {
                return recipe;
            }
        }
        
        return null;
    }
}
