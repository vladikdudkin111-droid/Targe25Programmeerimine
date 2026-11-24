using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Core.Domain;
using TARge25Shop.Models.Account;
using TARge25Shop.Core.Dto;
using System.Diagnostics;
using TARge25Shop.Models;


namespace TARge25Shop.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailServices _emailServices;


        public AccountController
            (
                UserManager<ApplicationUser> userManager,
                SignInManager<ApplicationUser> signInManager,
                IEmailServices emailServices
            )
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailServices = emailServices;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = vm.Email,
                    Name = vm.Name,
                    Email = vm.Email,
                    City = vm.City
                };

                var result = await _userManager.CreateAsync(user, vm.Password);

                if (result.Succeeded)
                {
                    var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

                    var confirmationLink =
                        Url.Action("ConfirmEmail", "Account",
                        new { userId = user.Id, token = token },
                        Request.Scheme);

                    EmailTokenDto newsignup = new();
                    newsignup.Token = token;
                    newsignup.Body = $"Please confirm your account by clicking this link: <a href='{confirmationLink}'>Confirm Email</a>";
                    newsignup.Subject = "SHOP Confirm your email";
                    newsignup.To = user.Email;

                    if(_signInManager.IsSignedIn(User) && User.IsInRole("Admin"))
                    {
                        return RedirectToAction("ListUsers", "Administration");
                    }

                    _emailServices.SendEmailToken(newsignup, token);
                    List<string> errordatas =
                        [
                        "Area", "Accounts",
                        "Issue", "Success",
                        "StatusMessage", "Registration Sucess",
                        "ActedOn", $"{vm.Email}",
                        "CreatedAccountData", $"{vm.Email}\n{vm.City}\n[password hidden]\n[password hidden]"
                        ];
                    ViewBag.ErrorData = errordatas;
                    ViewBag.ErrorTitle = "Registration Success";
                    ViewBag.ErrorMessage = "Please check your email to confirm your account.";

                    return View("ConfirmationEmailMessage");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            // If we got this far, something failed; redisplay the form
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (userId == null || token == null)
            {
                return RedirectToAction("Index", "Home");
            }
            //otsib ülesse kasutajaid läbi Id
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                ViewBag.ErrorMessage = $"The user with id of {userId} is not valid";
                return View("NotFound");
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);
            List<string> errordatas =
                    [
                    "Area", "Account",
                    "Issue", "Success",
                    "StatusMessage", "Registration Success",
                    "ActedOn", $"{user.Email}",
                    "CreatedAccountData", $"{user.Email}\n{user.City}\n[password hidden]"
                    ];

            if (result.Succeeded)
            {
                errordatas =
                    [
                    "Area", "Account",
                    "Issue", "Success",
                    "StatusMessage", "Registration Success",
                    "ActedOn", $"{user.Email}",
                    "CreatedAccountData", $"{user.Email}\n{user.City}\n[password hidden]"
                    ];
                ViewBag.ErrorMessage = errordatas;
                return View();
            }

            ViewBag.ErrorDatas = errordatas;
            ViewBag.ErrorTitles = "Email cannot be confirmed";
            ViewBag.ErrorMessage = $"The user email, with userid of {userId}, cannot be confirmed";
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier});
        }


        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl, bool googleError = false)
        {
            if (googleError)
                ModelState.AddModelError(string.Empty, "Google login was cancelled or failed.");
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
        {
            if (ModelState.IsValid)
            {
                //otsib sinu emaili DB-st ülesse
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user != null && !user.EmailConfirmed &&
                    (await _userManager.CheckPasswordAsync(user, model.Password)))
                {
                    ModelState.AddModelError(string.Empty, "Email not confirmed yet");
                    return View(model);
                }

                var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, true);
                
                if(result.Succeeded)
                {
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }

                if (result.IsLockedOut)
                {
                    return View("AccountLocked");
                }

                ModelState.AddModelError("", "Invalid login Attempt");
            }

            return View(model);
        }

        // Suuname kasutaja Google sisselogimise lehele.
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GoogleLogin(string? returnUrl)
        {
            var schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
            if (!schemes.Any(scheme => scheme.Name == "Google"))
            {
                ModelState.AddModelError(string.Empty, "Google login is not configured.");
                return View("Login", new LoginViewModel());
            }

            var redirectUrl = Url.Action(nameof(GoogleLoginCallback), "Account", new { returnUrl });
            var properties = _signInManager.ConfigureExternalAuthenticationProperties("Google", redirectUrl);
            return Challenge(properties, "Google");
        }

        // Töötleme Google vastust ja logime kasutaja sisse.
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleLoginCallback(string? returnUrl)
        {
            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null || info.LoginProvider != "Google")
                return await GoogleLoginError("Google login failed.");

            var result = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: false);

            if (result.Succeeded)
                return GoogleLoginRedirect(returnUrl);

            if (result.IsLockedOut || result.IsNotAllowed || result.RequiresTwoFactor)
                return await GoogleLoginError("This account cannot sign in using Google.");

            // Uue konto jaoks peab Google olema e-posti aadressi kinnitanud.
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var verified = info.Principal.FindFirstValue("google_email_verified")
                ?? info.Principal.FindFirstValue("google_oidc_email_verified");
            if (string.IsNullOrWhiteSpace(email) || !bool.TryParse(verified, out var isVerified) || !isVerified)
                return await GoogleLoginError("Google did not provide a verified email address.");

            // Olemasolevat kohalikku kontot ei seota automaatselt e-posti järgi.
            if (await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey) != null ||
                await _userManager.FindByEmailAsync(email) != null ||
                await _userManager.FindByNameAsync(email) != null)
                return await GoogleLoginError("An account already exists. Please use your original login method.");

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Name = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email,
                City = string.Empty
            };

            // Loome kasutaja ilma kohaliku paroolita ja seome Google konto.
            var createResult = await _userManager.CreateAsync(user);
            if (!createResult.Succeeded)
                return await GoogleLoginError("Unable to create the Google account.");

            var linkResult = await _userManager.AddLoginAsync(user, info);
            if (!linkResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return await GoogleLoginError("Unable to link the Google account.");
            }

            var signInResult = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: false);
            if (!signInResult.Succeeded)
                return await GoogleLoginError("Unable to sign in using Google.");

            return GoogleLoginRedirect(returnUrl);
        }

        // Kuvame veateate ja eemaldame ajutise välise sisselogimise küpsise.
        private async Task<IActionResult> GoogleLoginError(string message)
        {
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            ModelState.AddModelError(string.Empty, message);
            return View("Login", new LoginViewModel());
        }

        // Lubame suunamist ainult oma rakenduse lehtedele.
        private IActionResult GoogleLoginRedirect(string? returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl!);

            return RedirectToAction("Index", "Home");
        }

        // Alustame Google konto sidumist sisselogitud kasutajaga.
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkGoogleAccount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
            if (!schemes.Any(scheme => scheme.Name == "Google"))
                return await GoogleLinkMessage("Google login is not configured.", false);

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            var redirectUrl = Url.Action(nameof(LinkGoogleCallback), "Account");
            var properties = _signInManager.ConfigureExternalAuthenticationProperties(
                "Google", redirectUrl, user.Id);
            return Challenge(properties, "Google");
        }

        // Seome Google konto ainult hetkel sisselogitud kasutajaga.
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> LinkGoogleCallback()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            // Kontrollime, kas Google vastus kuulub samale kasutajaseansile.
            var info = await _signInManager.GetExternalLoginInfoAsync(user.Id);
            if (info == null || info.LoginProvider != "Google")
                return await GoogleLinkMessage("Google login information not found. Try linking again.", false);

            // Kontrollime, kas Google konto on juba seotud.
            var linkedUser = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            if (linkedUser != null)
            {
                if (linkedUser.Id == user.Id)
                    return await GoogleLinkMessage("Google account is already linked to your account.", true);

                return await GoogleLinkMessage("This Google account is linked to another account. Sign in to that account or use another Google account.", false);
            }

            // Lisame välise sisselogimise olemasolevale kasutajale.
            var result = await _userManager.AddLoginAsync(user, info);
            if (!result.Succeeded)
            {
                // Kuvame tegelikud Identity vead, mitte üldise veateate.
                var errors = string.Join("; ", result.Errors.Select(error => error.Code + ": " + error.Description));
                return await GoogleLinkMessage(errors, false);
            }

            await _signInManager.RefreshSignInAsync(user);
            return await GoogleLinkMessage("Google account linked successfully.", true);
        }

        // Eemaldame ajutise küpsise ning kuvame sidumise tulemuse.
        private async Task<IActionResult> GoogleLinkMessage(string message, bool success)
        {
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            TempData["GoogleLinkMessage"] = message;
            TempData["GoogleLinkSuccess"] = success;
            return RedirectToAction("Index", "Home");
        }

        // Logime kasutaja turvaliselt kontolt välja.
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            // Lõpetame kasutaja sisselogimisseansi.
            await _signInManager.SignOutAsync();

            // Suuname kasutaja avalehele.
            return RedirectToAction("Index", "Home");
        }

        // Näitame sisselogitud kasutajale parooli muutmise vormi.
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        // Kontrollime vana parooli ja salvestame uue parooli.
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Leiame hetkel sisselogitud kasutaja.
            var user = await _userManager.GetUserAsync(User);
            // Kui kasutajat ei leitud, suuname Login vaatesse.
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            // ChangePasswordAsync kontrollib vana parooli ja määrab uue.
            var result = await _userManager.ChangePasswordAsync(
                user, model.CurrentPassword, model.NewPassword);

            if (result.Succeeded)
            {
                // Värskendame sisselogimist, et kasutaja jääks sisse logituks.
                await _signInManager.RefreshSignInAsync(user);
                return RedirectToAction(nameof(ChangePasswordConfirmation));
            }

            // Näitame kasutajale Identity poolt tagastatud vead.
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        [Authorize]
        public IActionResult ChangePasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null && await _userManager.IsEmailConfirmedAsync(user))
                {
                    //muutuja token tuleb uus token genereerida
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    //muutja passwordResetLink, mis viib Resetpassword vaatele
                    var passwordResetLink = Url.Action("ResetPassword", "Account", new { email = model.Email, token = token }, Request.Scheme);

                    //saadame emaili
                    var emailDto = new EmailDto
                    {
                        //emaili sisu
                        To = model.Email,
                        Subject = "reset your password",
                        Body = $"Please reset your password by clicking <a href='{passwordResetLink}'>here</a>"
                    };

                    _emailServices.SendEmail(emailDto);

                    return View("ForgotPasswordConfirmation");
                }
                return View("ForgotPasswordConfirmation");
            }
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult ResetPassword(string email, string token)
        {
            //kui token või email on null, siis tuleb sõnum, 
            //Invalid password reset token
            if (token == null || email == null)
            {
                ModelState.AddModelError("", "Invalid password reset token");
            }

            return View(new ResetPasswordViewModel
            {
                Email = email ?? string.Empty,
                Token = token ?? string.Empty
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Otsime kasutaja sisestatud e-posti aadressi järgi.
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user != null)
                {
                    // ResetPasswordAsync kontrollib tokenit ja määrab uue parooli.
                    var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);

                    // Kui parooli muutmine õnnestus, näitame kinnituse vaadet.
                    if (result.Succeeded)
                    {
                        return View("ResetPasswordConfirmation");
                    }

                    // Kuvame kasutajale parooli vahetamise vead.
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                else
                {
                    // Turvalisuse huvides ei avalda, kas e-posti aadress on registreeritud.
                    return View("ResetPasswordConfirmation");
                }
            }

            // Vigade korral näitame vormi uuesti.
            return View(model);
        }
    }
}
