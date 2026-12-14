using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// The Login screen. If this PC remembers a player, it signs back in and goes straight to
/// the main menu. Otherwise the player can sign in, create an account, or play as a guest.
/// The buttons are hooked up in code, so their On Click lists should be empty.
/// </summary>
public class LoginMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button signInButton;
    [SerializeField] private Button createAccountButton;
    [SerializeField] private Button guestButton;
    [SerializeField] private TMP_Text messageText;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool busy;

    void Awake()
    {
        if (signInButton != null) signInButton.onClick.AddListener(OnSignInPressed);
        if (createAccountButton != null) createAccountButton.onClick.AddListener(OnCreateAccountPressed);
        if (guestButton != null) guestButton.onClick.AddListener(OnGuestPressed);
    }

    async void Start()
    {
        AccountManager account = AccountManager.Instance;

        // Cloud turned off in the editor: skip straight to the menu with the local saves
        if (account == null || !account.CloudEnabled)
        {
            GoToMainMenu();
            return;
        }

        // Came here from the main menu (e.g. a guest pressing Create Account)
        if (account.IsSignedIn)
        {
            ShowMessage(account.IsGuest
                ? "You're playing as a guest. Create Account keeps your guest saves."
                : $"Signed in as {account.AccountName}.");
            return;
        }

        SetBusy(true, "Connecting...");
        await account.InitializeAsync();
        if (this == null) return;

        if (account.HasRememberedSession)
        {
            SetBusy(true, "Signing in...");
            AuthResult result = await account.ResumeSessionAsync();
            if (this == null) return;

            // Signed back in, or offline: either way play with this player's local saves
            if (result.Success || result.Offline)
            {
                GoToMainMenu();
                return;
            }
        }

        SetBusy(false, "");
    }

    async void OnSignInPressed()
    {
        if (busy) return;

        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        if (username == "" || password == "")
        {
            ShowMessage("Enter your username and password.");
            return;
        }

        SetBusy(true, "Signing in...");
        AuthResult result = await AccountManager.Instance.SignInAsync(username, password);
        HandleResult(result);
    }

    async void OnCreateAccountPressed()
    {
        if (busy) return;

        string username = usernameInput.text.Trim();
        string password = passwordInput.text;
        string problem = AccountManager.ValidateNewCredentials(username, password);
        if (problem != null)
        {
            ShowMessage(problem);
            return;
        }

        SetBusy(true, "Creating account...");
        AuthResult result = await AccountManager.Instance.CreateAccountAsync(username, password);
        HandleResult(result);
    }

    async void OnGuestPressed()
    {
        if (busy) return;

        AccountManager account = AccountManager.Instance;

        // Already signed in (came from the main menu): just go back
        if (account.IsSignedIn)
        {
            GoToMainMenu();
            return;
        }

        SetBusy(true, "Starting guest session...");
        AuthResult result = await account.PlayAsGuestAsync();
        if (this == null) return;

        // No connection: play offline with the local saves
        if (result.Offline)
        {
            account.UseLocalProfile();
            GoToMainMenu();
            return;
        }

        HandleResult(result);
    }

    void HandleResult(AuthResult result)
    {
        if (this == null) return;

        if (result.Success)
        {
            GoToMainMenu();
            return;
        }

        SetBusy(false, result.Message);
    }

    void SetBusy(bool value, string message)
    {
        busy = value;

        if (signInButton != null) signInButton.interactable = !value;
        if (createAccountButton != null) createAccountButton.interactable = !value;
        if (guestButton != null) guestButton.interactable = !value;
        if (usernameInput != null) usernameInput.interactable = !value;
        if (passwordInput != null) passwordInput.interactable = !value;

        ShowMessage(message);
    }

    void ShowMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }

    void GoToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }
}