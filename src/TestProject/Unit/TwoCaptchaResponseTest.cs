using static TqkLibrary.Http.Api.Captcha.Services.TwoCaptchaApi;

namespace TestProject.Unit
{
    [TestClass]
    public class TwoCaptchaResponseTest
    {
        [DataTestMethod]
        [DataRow(0, "CAPCHA_NOT_READY", TwoCaptchaState.NotReady)]
        [DataRow(1, "abc", TwoCaptchaState.Success)]
        [DataRow(0, "", TwoCaptchaState.Error)]
        [DataRow(0, "CAPCHA", TwoCaptchaState.Error)]
        [DataRow(0, "NOT", TwoCaptchaState.Error)]
        [DataRow(0, null, TwoCaptchaState.Error)]
        [DataRow(0, "ERROR_CAPTCHA_UNSOLVABLE", TwoCaptchaState.Error)]
        public void CheckState(int status, string? request, TwoCaptchaState expected)
        {
            TwoCaptchaResponse response = new() { Status = status, Request = request };
            Assert.AreEqual(expected, response.CheckState());
        }
    }
}
