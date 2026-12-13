using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(Collider2D))]
public class PlayerMovement : MonoBehaviour
{
    Vector2 moveInput;
    Rigidbody2D rigidBody;
    [SerializeField] float runSpeed = 5f;
    [SerializeField] float walkSpeed = 5f;
    [SerializeField] float jumpSpeed = 4f;
    [SerializeField] float climbSpeed = 140f;
    [SerializeField] GameObject bullet;
    [SerializeField] Transform gun;
    int collectedCoins = 0;

    [SerializeField] AudioClip coinSFX;

    [SerializeField] float deathDelayTime = 1f;
    [SerializeField] float FinishDelayTime = 1f;
    float gravity;
    bool isAlive = true;
    Animator myAnimator;
    CapsuleCollider2D capsuleCollider;
    BoxCollider2D boxCollider;
    bool canJump = true;
    [SerializeField] TextMeshProUGUI victoryText;
    [SerializeField] float victoryDelayTime = 5f;
    [SerializeField] float victoryTextDelay = 1.5f;
    bool finished;
    [SerializeField] TextMeshProUGUI coinText;
    [SerializeField] Transform coinsParent;

    int totalCoins;
    const int MaxLives = 3;
    static int lives = MaxLives;
    TextMeshProUGUI livesText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { lives = MaxLives; }

    void CreateLivesHUD()
    {
        GameObject root = new GameObject("LivesHUD", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        GameObject label = new GameObject("LivesText", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(root.transform, false);
        livesText = label.GetComponent<TextMeshProUGUI>();
        if (coinText != null) livesText.font = coinText.font;
        livesText.fontSize = 28;
        livesText.color = Color.white;
        livesText.alignment = TextAlignmentOptions.Right;
        livesText.raycastTarget = false;
        RectTransform rect = livesText.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-24, -24);
        rect.sizeDelta = new Vector2(340, 55);
        UpdateLivesHUD();
    }

    void UpdateLivesHUD()
    {
        if (livesText != null) livesText.text = lives > 0 ? "VIDAS: " + lives + "/" + MaxLives : "GAME OVER";
    }




    void Start()
    {
        if (victoryText != null) 
        {
            victoryText.gameObject.SetActive(false);
            victoryText.text = "VICTORY";
        }


        totalCoins = coinsParent.childCount;
        UpdateCoinText();
        CreateLivesHUD();

        rigidBody = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        capsuleCollider = GetComponent<CapsuleCollider2D>();
        GetGravity();
        boxCollider = GetComponent<BoxCollider2D>();
    }

    void UpdateCoinText()
    {
        if (coinText != null)
            coinText.text = collectedCoins + "/" + totalCoins;
    }

    void Update()
    {
        if(!isAlive) {return;}
        Run();
        FlipSprite();
        ClimbLadder();
        Die();
    }

    void OnMove(InputValue value)
    {
        if(!isAlive) {return;}
        moveInput = value.Get<Vector2>();
        
    }

    void Run()
    {
        bool sprint = Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        float currentSpeed = sprint ? runSpeed : walkSpeed;
        Vector2 playerVelocity = new Vector2(moveInput.x * currentSpeed, rigidBody.linearVelocity.y);
        rigidBody.linearVelocity = playerVelocity;
        bool playerHasHorizontalSpeed = Mathf.Abs(rigidBody.linearVelocity.x) > Mathf.Epsilon;
        myAnimator.SetBool("isRunning", playerHasHorizontalSpeed);    
    }

    void FlipSprite()
    {
        bool playerHasHorizontalSpeed = Mathf.Abs(rigidBody.linearVelocity.x) > Mathf.Epsilon;
        if (playerHasHorizontalSpeed)
        {
            transform.localScale = new Vector2(Mathf.Sign(rigidBody.linearVelocity.x), 1f);
        }
    }

    void OnJump(InputValue value)
    {

        if (value.isPressed && boxCollider.IsTouchingLayers(LayerMask.GetMask("Ground")) && canJump)
        {
            rigidBody.linearVelocity += new Vector2(0f, jumpSpeed);
        }
    }

    void ClimbLadder()
    {
        bool playerHasVerticalSpeed = Mathf.Abs(rigidBody.linearVelocity.y) > Mathf.Epsilon;
        
        if (boxCollider.IsTouchingLayers(LayerMask.GetMask("Ladder")) )
        {
            myAnimator.SetBool("isClimbing", playerHasVerticalSpeed);
            Vector2 climbVelocity = new Vector2(rigidBody.linearVelocity.x, moveInput.y * climbSpeed);
            rigidBody.linearVelocity = climbVelocity;
            rigidBody.gravityScale = 0;
            canJump = false;
        }

        else
        {
            myAnimator.SetBool("isClimbing", false);
            rigidBody.gravityScale = gravity;
            canJump = true;

        }


    }

    void GetGravity()
    {
        gravity = rigidBody.gravityScale;
    }

    void Die()
    {
        if (!isAlive || finished) return;
        if(capsuleCollider.IsTouchingLayers(LayerMask.GetMask("Enemy" ,"Hazards", "Water")) || boxCollider.IsTouchingLayers(LayerMask.GetMask("Enemy", "Hazards", "Water")))
        {
            isAlive = false;
            lives = Mathf.Max(0, lives - 1);
            UpdateLivesHUD();
            rigidBody.linearVelocity = new Vector2 (0, 0);
            myAnimator.SetTrigger("Dying"); 
            capsuleCollider.enabled = false;
            boxCollider.enabled = false;
            rigidBody.gravityScale = 1f;
            Invoke(nameof(ReloadScene), lives == 0 ? Mathf.Max(2f, deathDelayTime) : deathDelayTime);
            
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {


        if (!isAlive || finished) return;

        if (collision.gameObject.layer == LayerMask.NameToLayer("Coin"))
        {
            if (!collision.gameObject.activeSelf) return;
            
            AudioSource.PlayClipAtPoint(coinSFX, transform.position);
            collision.gameObject.SetActive(false);
            collectedCoins++;
            Destroy(collision.gameObject);
            UpdateCoinText();
        }

        if (collision.gameObject.layer == LayerMask.NameToLayer("Door") && !finished)
        {
            finished = true;
            myAnimator.SetTrigger("Finished");
            StartCoroutine(LoadNextScene());
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Hazards"))
        {
            Die();
        }
    }

    void OnAttack(InputValue value)
    {
        if(!isAlive) {return;}
        Instantiate(bullet, gun.position, transform.rotation);
    }

    public void ReloadScene()
    {
        int currentIndex = SceneManager.GetActiveScene().buildIndex;
        if (lives == 0)
        {
            lives = MaxLives;
            SceneManager.LoadScene(0);
        }
        else SceneManager.LoadScene(currentIndex);
    }


    IEnumerator LoadNextScene()
    {
        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
        bool isLastLevel = nextIndex == SceneManager.sceneCountInBuildSettings;

        if (isLastLevel)
        {
            yield return new WaitForSecondsRealtime(victoryTextDelay);

            if (victoryText != null)
                victoryText.gameObject.SetActive(true);

            yield return new WaitForSecondsRealtime(victoryDelayTime);
            lives = MaxLives;
            SceneManager.LoadScene(0);
        }
        else
        {
            yield return new WaitForSecondsRealtime(FinishDelayTime);
            SceneManager.LoadScene(nextIndex);
        }
    }



}
