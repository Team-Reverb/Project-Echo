using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

/// <summary>Result of a sign in attempt. Message is shown to the player when it fails.</summary>
public struct AuthResult
{
    public bool Success;
    public bool Offline;
    public string Message;

    public static AuthResult Ok() => new AuthResult { Success = true };
    public static AuthResult NoConnection() => new AuthResult { Offline = true, Message = "Couldn't connect. Check your internet connection." };
    public static AuthResult Fail(string message) => new AuthResult { Message = message };
}

/// <summary>
/// Handles signing in to Unity Gaming Services: guest, username and password sign in,
/// creating accounts, and signing out. Creates itself when the game starts.
///
/// After any sign in it switches the save folder to that player and fires SignedIn,
/// which starts the cloud sync in CloudSaveManager.
/// The sign in is remembered on this PC, so the Login screen can skip itself next time.
/// </summary>
public class AccountManager : MonoBehaviour
{
    public static AccountManager Instance { get; private set; }

    const string AccountNamePrefKey = "EotP.AccountName"; // empty for guests

    public event Action SignedIn;
    public event Action SignedOut;

    /// <summary>False in the editor when Tools/Save System/Cloud Sync is unticked. Always true in builds.</summary>
    public bool CloudEnabled { get; private set; } = true;

    public bool IsSignedIn => servicesReady && AuthenticationService.Instance.IsSignedIn;
    public bool IsGuest => IsSignedIn && string.IsNullOrEmpty(AccountName);
    public string AccountName => PlayerPrefs.GetString(AccountNamePrefKey, "");

    /// <summary>True if this PC remembers a previous sign in (guest or account) that can be resumed.</summary>
    public bool HasRememberedSession => servicesReady && AuthenticationService.Instance.SessionTokenExists;

    bool servicesReady;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("[AccountManager]");
        go.AddComponent<AccountManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

#if UNITY_EDITOR
        CloudEnabled = UnityEditor.EditorPrefs.GetBool(CloudSaveManager.EditorSyncPrefKey, true);
#endif
    }

    /// <summary>Starts Unity Services. Returns false if cloud is turned off or it couldn't start.</summary>
    public async Task<bool> InitializeAsync()
    {
        if (!CloudEnabled) return false;
        if (servicesReady) return true;

        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            servicesReady = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Account] Couldn't start Unity Services: {e.Message}");
        }
        return servicesReady;
    }

    /// <summary>Signs back in as whoever last signed in on this PC (guest or account).</summary>
    public Task<AuthResult> ResumeSessionAsync()
    {
        return RunSignInAsync(
            () => AuthenticationService.Instance.SignInAnonymouslyAsync(),
            null,
            "Couldn't sign you back in. Please sign in again.");
    }

    /// <summary>Starts a new guest player. Guests can't sign back in on another PC.</summary>
    public async Task<AuthResult> PlayAsGuestAsync()
    {
        if (!await InitializeAsync()) return AuthResult.NoConnection();

        // Make sure this creates a new guest instead of resuming an old player
        if (!AuthenticationService.Instance.IsSignedIn && AuthenticationService.Instance.SessionTokenExists)
            AuthenticationService.Instance.ClearSessionToken();

        return await RunSignInAsync(
            () => AuthenticationService.Instance.SignInAnonymouslyAsync(),
            "",
            "Couldn't start a guest session.");
    }

    public Task<AuthResult> SignInAsync(string username, string password)
    {
        return RunSignInAsync(
            () => AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password),
            username,
            "Sign in failed. Check your username and password.");
    }

    /// <summary>
    /// Creates an account. If the player is currently a guest, the username and password are
    /// added to the guest player instead, so its saves (local and cloud) are kept.
    /// </summary>
    public async Task<AuthResult> CreateAccountAsync(string username, string password)
    {
        const string failMessage = "Couldn't create the account. That username may already be taken.";

        if (IsGuest)
        {
            try
            {
                await AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);
            }
            catch (Exception e)
            {
                return HandleError(e, failMessage);
            }

            SetAccountName(username);
            Debug.Log($"[Account] Guest turned into account '{username}'. Saves kept.");
            return AuthResult.Ok();
        }

        return await RunSignInAsync(
            () => AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(username, password),
            username,
            failMessage);
    }

    /// <summary>Signs out and forgets this PC's remembered sign in. Switches to the local save folder.</summary>
    public void SignOut()
    {
        if (servicesReady && AuthenticationService.Instance.IsSignedIn)
            AuthenticationService.Instance.SignOut(true); // true also clears the remembered session

        PlayerPrefs.DeleteKey(AccountNamePrefKey);
        PlayerPrefs.Save();
        UseLocalProfile();

        Debug.Log("[Account] Signed out.");
        SignedOut?.Invoke();
    }

    /// <summary>Uses the shared offline save folder. For playing with no account and no connection.</summary>
    public void UseLocalProfile()
    {
        SaveSystem.SetProfile(SaveSystem.LocalProfile);
        if (SaveManager.Instance != null) SaveManager.Instance.ReloadProfile();
    }

    /// <summary>Returns an error message, or null if the username and password follow UGS's rules.</summary>
    public static string ValidateNewCredentials(string username, string password)
    {
        if (!Regex.IsMatch(username ?? "", @"^[A-Za-z0-9.\-@_]{3,20}$"))
            return "Username must be 3 to 20 characters: letters, numbers, and . - @ _";

        if (password == null || password.Length < 8 || password.Length > 30)
            return "Password must be 8 to 30 characters.";

        bool hasLower = Regex.IsMatch(password, "[a-z]");
        bool hasUpper = Regex.IsMatch(password, "[A-Z]");
        bool hasNumber = Regex.IsMatch(password, "[0-9]");
        bool hasSymbol = Regex.IsMatch(password, "[^A-Za-z0-9]");
        if (!hasLower || !hasUpper || !hasNumber || !hasSymbol)
            return "Password needs a lowercase letter, an uppercase letter, a number and a symbol.";

        return null;
    }

    async Task<AuthResult> RunSignInAsync(Func<Task> signIn, string accountName, string failMessage)
    {
        if (!await InitializeAsync()) return AuthResult.NoConnection();

        try
        {
            // Switching from another player: sign out of it first
            if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut();
            await signIn();
        }
        catch (Exception e)
        {
            return HandleError(e, failMessage);
        }

        // null means keep the remembered name (resuming a session)
        if (accountName != null) SetAccountName(accountName);

        // Each player has their own save folder
        SaveSystem.SetProfile(AuthenticationService.Instance.PlayerId);
        if (SaveManager.Instance != null) SaveManager.Instance.ReloadProfile();

        string who = IsGuest ? "guest" : AccountName;
        Debug.Log($"[Account] Signed in as {who}. Player ID: {AuthenticationService.Instance.PlayerId}");

        SignedIn?.Invoke();
        return AuthResult.Ok();
    }

    void SetAccountName(string name)
    {
        PlayerPrefs.SetString(AccountNamePrefKey, name);
        PlayerPrefs.Save();
    }

    static AuthResult HandleError(Exception e, string failMessage)
    {
        Debug.LogWarning($"[Account] {e.GetType().Name}: {e.Message}");

        if (e is RequestFailedException request && request.ErrorCode == CommonErrorCodes.TransportError)
            return AuthResult.NoConnection();

        return AuthResult.Fail(failMessage);
    }
}