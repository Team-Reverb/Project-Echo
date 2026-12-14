using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Shows who is signed in on the main menu, with a Sign Out button.
/// Guests also get a Create Account button, which keeps their saves.
/// The buttons are hooked up in code, so their On Click lists should be empty.
/// </summary>
public class MainMenuAccount : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text accountText;
    [SerializeField] private Button signOutButton;
    [Tooltip("Optional. Only shown while playing as a guest.")]
    [SerializeField] private Button createAccountButton;

    [Header("Scenes")]
    [SerializeField] private string loginSceneName = "Login";

    private bool confirmingGuestSignOut;

    void Start()
    {
        if (signOutButton != null) signOutButton.onClick.AddListener(OnSignOutPressed);
        if (createAccountButton != null) createAccountButton.onClick.AddListener(OnCreateAccountPressed);
        Refresh();
    }

    void Refresh()
    {
        AccountManager account = AccountManager.Instance;
        bool signedIn = account != null && account.IsSignedIn;

        if (accountText != null)
        {
            if (account == null || !account.CloudEnabled) accountText.text = "Cloud sync off";
            else if (!signedIn) accountText.text = "Offline";
            else if (account.IsGuest) accountText.text = "Playing as Guest";
            else accountText.text = $"Signed in as {account.AccountName}";
        }

        if (signOutButton != null) signOutButton.gameObject.SetActive(signedIn);
        if (createAccountButton != null) createAccountButton.gameObject.SetActive(signedIn && account.IsGuest);
    }

    void OnSignOutPressed()
    {
        AccountManager account = AccountManager.Instance;
        if (account == null) return;

        // A guest can't sign back in, so ask once before they lose access to their saves
        if (account.IsGuest && !confirmingGuestSignOut)
        {
            confirmingGuestSignOut = true;
            if (accountText != null)
                accountText.text = "Guest saves can't be recovered after signing out. Press Sign Out again to confirm.";
            return;
        }

        account.SignOut();
        SceneManager.LoadScene(loginSceneName);
    }

    void OnCreateAccountPressed()
    {
        // Stays signed in as the guest, so Create Account on the Login screen keeps the saves
        SceneManager.LoadScene(loginSceneName);
    }
}