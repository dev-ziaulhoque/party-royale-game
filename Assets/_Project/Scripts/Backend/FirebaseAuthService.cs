using System;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Functions;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Backend
{
    /// <summary>
    /// Firebase Auth: anonymous guest first; Facebook / Google credentials link to the same account so the
    /// player keeps their progress on a new phone. The Facebook access token comes from the Facebook SDK
    /// for Unity and the Google ID token from a Google sign-in plugin (both need app IDs; see PHASE_6.md).
    /// </summary>
    public sealed class FirebaseAuthService : IAuthService
    {
        readonly FirebaseAuth auth = FirebaseAuth.DefaultInstance;
        readonly string region;

        public FirebaseAuthService(string functionsRegion) { region = functionsRegion; }

        public bool SignedIn => auth.CurrentUser != null;
        public bool IsGuest => auth.CurrentUser == null || auth.CurrentUser.IsAnonymous;
        public string UserId => auth.CurrentUser?.UserId;

        public async Task<bool> SignInGuestAsync()
        {
            if (auth.CurrentUser != null) return true;
            try
            {
                await auth.SignInAnonymouslyAsync();
                return auth.CurrentUser != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Guest sign-in failed: " + e.Message);
                return false;
            }
        }

        public Task<bool> LinkFacebookAsync(string accessToken) => Link(FacebookAuthProvider.GetCredential(accessToken));

        public Task<bool> LinkGoogleAsync(string idToken) => Link(GoogleAuthProvider.GetCredential(idToken, null));

        async Task<bool> Link(Credential credential)
        {
            if (auth.CurrentUser == null) return false;
            try
            {
                await auth.CurrentUser.LinkWithCredentialAsync(credential);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Link failed: " + e.Message);
                return false;
            }
        }

        public async Task<bool> DeleteAccountAsync()
        {
            if (auth.CurrentUser == null) return false;
            try
            {
                await FirebaseFunctions.GetInstance(region).GetHttpsCallable("deleteAccount", new HttpsCallableOptions()).CallAsync();
                auth.SignOut();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Delete account failed: " + e.Message);
                return false;
            }
        }
    }
}
