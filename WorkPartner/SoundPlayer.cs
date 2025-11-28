using System;
using System.Media; 

namespace WorkPartner
{
    public static class SoundPlayer
    {
        public static void PlayCompleteSound()
        {
            try
            {
                SystemSounds.Asterisk.Play();
            }
            catch (Exception)
            {
            }
        }

        public static void PlayPurchaseSound()
        {
            try
            {
                SystemSounds.Exclamation.Play();
            }
            catch (Exception) { }
        }

        public static void PlayNotificationSound()
        {
            try
            {
                SystemSounds.Beep.Play();
            }
            catch (Exception) { }
        }
    }
}
