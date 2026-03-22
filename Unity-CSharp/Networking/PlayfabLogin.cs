using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using System;
using UnityEngine.UI;
using System.Text.RegularExpressions;
using System.Collections;

public class PlayfabLogin : MonoBehaviour
{

    [Header("Register")]
    [SerializeField] private GameObject _registerPanel;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _registerButton;
    [SerializeField] private TMP_InputField _registerEmailInput;
    [SerializeField] private TMP_InputField _registerUsernameInput;
    [SerializeField] private TMP_InputField _registerPasswordInput;
    [SerializeField] private TMP_InputField _registerConfirmPasswordInput;
    [SerializeField] private GameObject _registerVerificationAccountPanel;
    private PlayFabAuthenticationContext _authenticationContext;
    private string _playerEmail;
    private float _verificationStartedInSeconds;
    private int _retryTimeInSeconds = 5;
    private int _maxTimeToRetryInSeconds = 30;

    [Header("Login")]
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private Button _guessLoginButton;
    [SerializeField] private Button _loginButton;
    [SerializeField] private TMP_InputField _loginUsernameInput;
    [SerializeField] private TMP_InputField _loginPasswordInput;    

    [Header("Password Reset")]
    [SerializeField] private GameObject _passwordResetPanel;
    [SerializeField] private Button _passwordResetButton;
    [SerializeField] private TMP_InputField _passwordResetEmailInput;
    [SerializeField] private GameObject _passwordResetEmailSentPanel;

    [Header("Misc")]
    [SerializeField] private UINavigation _uiNavigation;
    [SerializeField] private string _sceneToLoad;
    [SerializeField] private TMP_Text _errorText;
    
    private bool _guestLogin;
    private const int MIN_PASSWORD_LENGTH = 6;
    private const int MAX_PASSWORD_LENGTH = 100;
    private const int MIN_USERNAME_LENGTH = 3;
    private const int MAX_USERNAME_LENGTH = 20;

    private const string KEY_PLAYFAB_ID = "PLAYFAB_ID";
    private const string KEY_PLAYFAB_USERNAME = "PLAYFAB_USERNAME";
    private const string KEY_SESSION_ID = "SESSION_ID";
    private const string KEY_IS_VERIFIED = "isVerified";

    void Start()
    {
        PlayerPrefs.DeleteKey(KEY_PLAYFAB_ID);
        PlayerPrefs.DeleteKey(KEY_PLAYFAB_USERNAME);
        PlayerPrefs.DeleteKey(KEY_SESSION_ID);

        if (string.IsNullOrEmpty(PlayFabSettings.TitleId))
        {
            PlayFabSettings.TitleId = "YOUR_TITLE_ID";
        }
    }

    public void AccountLogin()
    {
        var request = new LoginWithPlayFabRequest
        {
            Username = _loginUsernameInput.text,
            Password = _loginPasswordInput.text,
        };

        PlayFabClientAPI.LoginWithPlayFab(request, OnLoginSuccess, OnError);
    }

    // 0 - Login
    // 1 - Register
    // 2 - Password Reset
    public void ShowUI(int uiStatus)
    {
        _errorText.text = "";

        if (uiStatus == 1)
        {
            _uiNavigation.SetSubmitButton(_registerButton);
            _registerPanel.SetActive(true);
            _backButton.gameObject.SetActive(true);

            _loginPanel.SetActive(false);
            _guessLoginButton.gameObject.SetActive(false);
            _passwordResetPanel.SetActive(false);
        }
        else if (uiStatus == 2)
        {
            _uiNavigation.SetSubmitButton(_passwordResetButton);
            _passwordResetPanel.SetActive(true);
            _backButton.gameObject.SetActive(true);

            _loginPanel.SetActive(false);
            _guessLoginButton.gameObject.SetActive(false);
            _registerPanel.SetActive(false);
        }
        else
        {
            _uiNavigation.SetSubmitButton(_loginButton);
            _loginPanel.SetActive(true);
            _guessLoginButton.gameObject.SetActive(true);

            _registerPanel.SetActive(false);
            _passwordResetPanel.SetActive(false);
            _backButton.gameObject.SetActive(false);
        }
    }

    public void RegisterAccount()
    {
        if (!HasValidAccountInfo(_registerEmailInput.text, _registerUsernameInput.text)) return;
        if (!HasValidPassword(_registerPasswordInput.text, _registerConfirmPasswordInput.text)) return;
        
        _errorText.SetText("");
        _playerEmail = _registerEmailInput.text;

        var request = new RegisterPlayFabUserRequest
        {
            TitleId = PlayFabSettings.TitleId,
            Email = _playerEmail,
            Username = _registerUsernameInput.text,
            DisplayName = _registerUsernameInput.text,
            Password = _registerPasswordInput.text,
            RequireBothUsernameAndEmail = true
        };

        PlayFabClientAPI.RegisterPlayFabUser(request, OnRegisterAccountSuccess, OnError);
    }

    public void ResetPassword()
    {
        if(!HasValidEmail(_passwordResetEmailInput.text))
        {
            _errorText.SetText($"Validate Email");
            return;
        }

        var request = new SendAccountRecoveryEmailRequest
        {
            Email = _passwordResetEmailInput.text,
            TitleId = PlayFabSettings.TitleId
        };

        PlayFabClientAPI.SendAccountRecoveryEmail(request, OnPasswordReset, OnError);
    }

    private void AddContactEmail()
    {
        var request = new AddOrUpdateContactEmailRequest
        {
            AuthenticationContext = _authenticationContext,
            EmailAddress = _playerEmail
        };

        PlayFabClientAPI.AddOrUpdateContactEmail(request, OnContactEmailSuccess, OnError);
    }

    public void GetPlayerTitleData()
    {
        var request = new GetUserDataRequest
        {
            AuthenticationContext = _authenticationContext,

        };

        PlayFabClientAPI.GetUserData(request, OnPlayerDataSuccess, OnError);
    }

    private bool HasValidAccountInfo(string email, string username)
    {

        if(!HasValidEmail(email))
        {
            _errorText.SetText($"Validate Email");
            return false;
        }

        if (username.Length < MIN_USERNAME_LENGTH)
        {
            _errorText.SetText($"Username must be {MIN_USERNAME_LENGTH} to {MAX_USERNAME_LENGTH} characters");
            return false;
        }
        if (username.Length > MAX_USERNAME_LENGTH)
        {
            _errorText.SetText($"Username must be {MIN_USERNAME_LENGTH} to {MAX_USERNAME_LENGTH} characters");
            return false;
        }

        return true;
    }

    private bool HasValidEmail(string email)
    {
        string emailPattern = @"^(?!\.)(""([^""\r\\]|\\[""\r\\])*""|"
        + @"([-a-z0-9!#$%&'*+/=?^_`{|}~]|(?<!\.)\.)*)(?<!\.)"
        + @"@[a-z0-9][\w\.-]*[a-z0-9]\.[a-z][a-z\.]*[a-z]$";

        Regex regex = new Regex(emailPattern, RegexOptions.IgnoreCase);
        if (!regex.IsMatch(email))
        {            
            return false;
        }
        
        return true;
    }

    private bool HasValidPassword(string password, string confirmPassword)
    {
        if(password.Length < MIN_PASSWORD_LENGTH)
        {
            _errorText.SetText($"Password must be {MIN_PASSWORD_LENGTH} to {MAX_PASSWORD_LENGTH} characters");
            return false;
        }
        if (password.Length > MAX_PASSWORD_LENGTH)
        {
            _errorText.SetText($"Password must be {MIN_PASSWORD_LENGTH} to {MAX_PASSWORD_LENGTH} characters");
            return false;
        }
        if (string.Compare(password,confirmPassword) != 0)
        {
            _errorText.SetText("Passwords must match");
            return false;
        }

        return true;
    }

    public void GuestLogin()
    {
        Guid guid = Guid.NewGuid();
        string guestId = guid.ToString();
        _guestLogin = true;
        var request = new LoginWithCustomIDRequest { CustomId = guestId, CreateAccount = true };
        PlayFabClientAPI.LoginWithCustomID(request, OnGuestLoginSuccess, OnError);
    }

    private void StoreSessionData(string playfabId, string sessionTicket, string username)
    {
        PlayerPrefs.SetString(KEY_PLAYFAB_ID, playfabId);        
        PlayerPrefs.SetString(KEY_SESSION_ID, sessionTicket);
        if (string.IsNullOrWhiteSpace(username) || _guestLogin)
            username = $"Player {UnityEngine.Random.Range(1,10000)}";
        PlayerPrefs.SetString(KEY_PLAYFAB_USERNAME, username);
    }

    private IEnumerator RetryPlayerData()
    {
        if (Time.time < _verificationStartedInSeconds + _maxTimeToRetryInSeconds)
        {
            _registerVerificationAccountPanel.SetActive(true);
            yield return new WaitForSeconds(_retryTimeInSeconds);
            GetPlayerTitleData();
        }
        else
        {
            _registerVerificationAccountPanel.SetActive(false);
        }
        yield break;
    }

    #region Playfab Callbacks
    private void OnRegisterAccountSuccess(RegisterPlayFabUserResult result)
    {
        Debug.Log($"Playfab Register Success");
        _errorText.SetText("");

        StoreSessionData(result.PlayFabId, result.SessionTicket, _registerUsernameInput.text);
        _authenticationContext = result.AuthenticationContext;
        AddContactEmail();
    }

    private void OnContactEmailSuccess(AddOrUpdateContactEmailResult result)
    {
        Debug.Log($"Playfab Email Success");
        _errorText.SetText("");
        _registerVerificationAccountPanel.SetActive(true);
        _verificationStartedInSeconds = Time.time;

        GetPlayerTitleData();
    }

    private void OnPlayerDataSuccess(GetUserDataResult result)
    {
        Debug.Log($"Playfab Player Data Success");
        if (result.Data.ContainsKey(KEY_IS_VERIFIED))
        {
            bool isVerified = false;

            if(bool.TryParse(result.Data[KEY_IS_VERIFIED].Value, out isVerified))
            {
                Debug.Log(SceneController.Instance + "   " + _sceneToLoad);
                SceneController.Instance.LoadScene(_sceneToLoad);
            }
        }
        else
        {            
            StartCoroutine(RetryPlayerData());
        }
    }

    private void OnGuestLoginSuccess(LoginResult result)
    {
        Debug.Log($"Playfab Guest Login Success");
        _errorText.SetText("");
        _authenticationContext = result.AuthenticationContext;
        StoreSessionData(result.PlayFabId, result.SessionTicket, _loginUsernameInput.text);
        SceneController.Instance.LoadScene(_sceneToLoad);
    }

    private void OnLoginSuccess(LoginResult result)
    {
        Debug.Log($"Playfab Login Success");
        _errorText.SetText("");
        _authenticationContext = result.AuthenticationContext;
        StoreSessionData(result.PlayFabId, result.SessionTicket, _loginUsernameInput.text);
        _verificationStartedInSeconds = Time.time;
        GetPlayerTitleData();
    }

    private void OnPasswordReset(SendAccountRecoveryEmailResult result)
    {
        Debug.Log($"Playfab Reset Password Success");
        _passwordResetEmailSentPanel.SetActive(true);
        _passwordResetEmailInput.SetTextWithoutNotify("");
        _passwordResetEmailInput.textComponent.SetText("blah");
        ShowUI(0);
    }

    private void OnError(PlayFabError error)
    {
        _errorText.SetText(error.ErrorMessage);
    }
    #endregion
}