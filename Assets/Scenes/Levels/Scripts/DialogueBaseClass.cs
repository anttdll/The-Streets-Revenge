using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DialogueSystem
{
    public class DialogueBaseClass : MonoBehaviour
    {
        protected IEnumerator WriteText(string input, Text textHolder, Color textColor, Font textFont,
                                        float delay, AudioSource audioSource, AudioClip sound)
        {
            textHolder.color = textColor;
            textHolder.font = textFont;

            for (int i = 0; i < input.Length; i++)
            {
                textHolder.text += input[i];

                // Toca só em letras/números, não em espaço ou pontuação
                if (audioSource != null && sound != null && char.IsLetterOrDigit(input[i]))
                {
                    audioSource.pitch = Random.Range(0.95f, 1.05f); // variação opcional
                    audioSource.PlayOneShot(sound);
                }

                yield return new WaitForSeconds(delay);
            }
        }
    }
}