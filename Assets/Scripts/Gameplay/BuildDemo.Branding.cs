using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private float _launchSplashUntil;
        private bool _showSplashCapture;
        private bool _capturePending;
        private float _captureNoticeUntil;
        private string _captureNotice;
        private bool LaunchSplashVisible => Time.unscaledTime < _launchSplashUntil;

        private void ShowLaunchSplash(float duration = 3.2f, bool showCapture = true)
        {
            _launchSplashUntil = Time.unscaledTime + duration;
            _showSplashCapture = showCapture;
        }

        private void DrawLaunchSplash(BattleLayout hud)
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            Fill(screen, new Color(.028f, .056f, .100f), 0f);
            var illustration = _art.Texture("LaunchArt");
            if (illustration != null)
                GUI.DrawTexture(screen, illustration, ScaleMode.ScaleAndCrop, true);

            GUI.matrix = Matrix4x4.TRS(hud.Origin, Quaternion.identity, new Vector3(hud.Scale, hud.Scale, 1f));
            float center = hud.Width * .5f;
            var title = new Rect(center - 204f, hud.Height * .16f, 408f, 66f);
            TitlePlaque(title, "Astral Guardians");
            if (_showSplashCapture && !_capturePending && WorldButton(new Rect(hud.Width - 93f, 13f, 78f, 33f), "화면 캡처"))
                RequestCapture();
            DrawCaptureNotice(hud);
            GUI.matrix = previous;
        }

        private void RequestCapture()
        {
            if (_capturePending) return;
            if (LaunchSplashVisible) _launchSplashUntil = Mathf.Max(_launchSplashUntil, Time.unscaledTime + .7f);
            _capturePending = true;
            _captureNoticeUntil = 0f;
            StartCoroutine(CaptureFrame());
        }

        private IEnumerator CaptureFrame()
        {
            yield return null;
            yield return new WaitForEndOfFrame();

            Texture2D image = null;
            try
            {
                image = ScreenCapture.CaptureScreenshotAsTexture();
                byte[] png = image.EncodeToPNG();
                string file = $"AstralGuardians_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
                _captureNotice = SaveCapture(file, png);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Screenshot failed: {exception.Message}");
                _captureNotice = "화면을 저장하지 못했습니다.";
            }
            finally
            {
                if (image != null) Destroy(image);
                _captureNoticeUntil = Time.unscaledTime + 3f;
                _capturePending = false;
            }
        }

        private static string SaveCapture(string file, byte[] png)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") >= 29)
            {
                SaveToAndroidGallery(file, png);
                return "갤러리의 Astral Guardians 앨범에 저장했습니다.";
            }
#endif
            string directory = Path.Combine(Application.persistentDataPath, "Screenshots");
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, file), png);
            return "앱의 Screenshots 폴더에 저장했습니다.";
        }

        private void DrawCaptureNotice(BattleLayout hud)
        {
            if (Time.unscaledTime >= _captureNoticeUntil) return;
            var notice = new Rect(hud.Width * .5f - 161f, hud.Height - 100f, 322f, 34f);
            Panel(notice, Ink, Gold);
            Label(notice, _captureNotice, _center, Cream);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void SaveToAndroidGallery(string file, byte[] png)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
            using var images = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
            using var collection = images.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
            using var values = new AndroidJavaObject("android.content.ContentValues");
            using var pending = new AndroidJavaObject("java.lang.Integer", 1);
            values.Call("put", "_display_name", file);
            values.Call("put", "mime_type", "image/png");
            values.Call("put", "relative_path", "Pictures/Astral Guardians");
            values.Call("put", "is_pending", pending);
            using var uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
            if (uri == null) throw new IOException("MediaStore did not create an image entry.");

            try
            {
                using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                {
                    if (stream == null) throw new IOException("MediaStore did not open the image.");
                    try
                    {
                        var bytes = new sbyte[png.Length];
                        Buffer.BlockCopy(png, 0, bytes, 0, png.Length);
                        stream.Call("write", bytes);
                    }
                    finally
                    {
                        stream.Call("close");
                    }
                }

                values.Call("clear");
                using var ready = new AndroidJavaObject("java.lang.Integer", 0);
                values.Call("put", "is_pending", ready);
                resolver.Call<int>("update", uri, values, null, null);
            }
            catch
            {
                resolver.Call<int>("delete", uri, null, null);
                throw;
            }
        }
#endif
    }
}
