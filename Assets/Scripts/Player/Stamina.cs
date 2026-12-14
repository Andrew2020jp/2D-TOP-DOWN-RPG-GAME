using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Stamina : Singleton<Stamina>
{
    public int CurrentStamina { get; private set; }
    private int Bonus => Cinderport.HarborGame.Instance ? Cinderport.HarborGame.Instance.Growth.StaminaBonus : 0;
    public int MaxStamina => maxStamina + Bonus;

    [SerializeField] private Sprite fullStaminaImage, emptyStaminaImage;
    [SerializeField] private int timeBetweenStaminaRefresh = 3;
    [SerializeField] private GameObject staminaIconPrefab;

    private Transform staminaContainer;
    private int startingStamina = 3;
    private int maxStamina;
    const string STAMINA_CONTAINER_TEXT = "Stamina Container";

    protected override void Awake()
    {
        base.Awake();

        maxStamina = startingStamina;
        CurrentStamina = MaxStamina;
    }

    private void Start()
    {
        UpdateStaminaImages();
    }

    public void UseStamina()
    {
        CurrentStamina = Mathf.Max(0, CurrentStamina - 1);
        UpdateStaminaImages();
    }

    public void RefreshStamina()
    {
        if (CurrentStamina < MaxStamina)
        {
            CurrentStamina++;
        }
        UpdateStaminaImages();
    }

    public void ResetStamina()
    {
        CurrentStamina = MaxStamina;
        StopAllCoroutines();
    }

    private const int MaxBaseStamina = 100 - Cinderport.HeroGrowth.RankLimit;

    public void Restore(int maximum, int current)
    {
        maxStamina = Mathf.Clamp(maximum - Bonus, 1, MaxBaseStamina);
        CurrentStamina = Mathf.Clamp(current, 0, MaxStamina);
        UpdateStaminaImages();
    }

    public void UpdateStaminaImages()
    {
        // Recharge even when the legacy icon panel is absent or inactive.
        StopAllCoroutines();
        if (CurrentStamina < MaxStamina)
            StartCoroutine(RefreshStaminaRoutine());

        if (Cinderport.HarborGame.Instance) return;
        if (staminaContainer == null)
        {
            GameObject container = GameObject.Find(STAMINA_CONTAINER_TEXT);
            if (container == null) return;
            staminaContainer = container.transform;
        }

        // Use the actual number of children currently in the container 
        // to avoid index out of bounds errors
        int childCount = staminaContainer.childCount;

        for (int i = 0; i < maxStamina; i++)
        {
            // Safety check: skip if the UI hasn't caught up to the logic yet
            if (i >= childCount) break;

            Transform child = staminaContainer.GetChild(i);
            Image image = child.GetComponent<Image>();

            if (image != null)
            {
                image.sprite = (i <= CurrentStamina - 1) ? fullStaminaImage : emptyStaminaImage;
            }
        }
    }

    private IEnumerator RefreshStaminaRoutine()
    {
        yield return new WaitForSeconds(timeBetweenStaminaRefresh);
        RefreshStamina();
    }

    public void IncreaseMaxStamina(int amount)
    {
        if (amount <= 0) return;
        int headroom = Mathf.Max(0, MaxBaseStamina - maxStamina);
        amount = Mathf.Min(amount, headroom);
        for (int i = 0; i < amount; i++)
        {
            maxStamina++;

            if (staminaIconPrefab != null && staminaContainer != null && staminaContainer.childCount < maxStamina)
            {
                // Instantiate and wait a frame or force the hierarchy to update
                GameObject newIcon = Instantiate(staminaIconPrefab, staminaContainer);
                newIcon.name = "Stamina Image " + maxStamina;
            }
        }

        CurrentStamina = MaxStamina;

        // Use a slight delay to let Unity's UI/Transform system catch up
        StartCoroutine(UpdateUIAfterFrame());
    }

    private IEnumerator UpdateUIAfterFrame()
    {
        yield return new WaitForEndOfFrame();
        UpdateStaminaImages();
    }

    /*
    private void UpdateStaminaImages()
    {
        for(int i = 0; i < maxStamina; i++)
        {
            if(i <= CurrentStamina - 1) {
                staminaContainer.GetChild(i).GetComponent<Image>().sprite = fullStaminaImage;
            } else {
                staminaContainer.GetChild(i).GetComponent<Image>().sprite = emptyStaminaImage;
            }
        }

        if(CurrentStamina < maxStamina)
        {
            StopAllCoroutines();
            StartCoroutine(RefreshStaminaRoutine());
        }
    }
    */
}
