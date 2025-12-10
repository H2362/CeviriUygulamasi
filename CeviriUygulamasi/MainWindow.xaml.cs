using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls; // ComboBox'ı kullanmak için bu using gereklidir

namespace CeviriUygulamasi
{
    public partial class MainWindow : Window
    {
        // MyMemory API Endpoint'i ve isteğe bağlı email
        private readonly string MyMemory_Endpoint = "https://api.mymemory.translated.net/get?";
        private readonly string EmailForHigherLimit = "";

        // Uygulama başlangıcında arayüzü hazırlar
        public MainWindow()
        {
            InitializeComponent();
            // SourceLanguageComboBox'ı eklediğimiz için bu metni başlangıçta güncelleyebiliriz
            SourceLanguageTextBlock.Text = "Kaynak Dil: Seçiniz";
        }

        // Dil kodunu tam isme çeviren yardımcı metot
        private string GetLanguageName(string code)
        {
            return code.ToLowerInvariant() switch
            {
                "en" => "İngilizce",
                "tr" => "Türkçe",
                "de" => "Almanca",
                "es" => "İspanyolca",
                "fr" => "Fransızca",
                _ => code.ToUpperInvariant()
            };
        }

        private async void TranslateButton_Click(object sender, RoutedEventArgs e)
        {
            string textToTranslate = SourceTextBox.Text;

            // YENİ: Kaynak dili, SourceLanguageComboBox'tan oku
            string sourceLanguageCode = (SourceLanguageComboBox.SelectedItem as ComboBoxItem)?.Content.ToString().ToLowerInvariant();

            // Hedef dili, TargetLanguageComboBox'tan oku
            string targetLanguageCode = (TargetLanguageComboBox.SelectedItem as ComboBoxItem)?.Content.ToString().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(textToTranslate) || string.IsNullOrWhiteSpace(targetLanguageCode) || string.IsNullOrWhiteSpace(sourceLanguageCode))
            {
                StatusTextBlock.Text = "Lütfen çevrilecek metni girin, bir kaynak ve bir hedef dil seçin.";
                SourceLanguageTextBlock.Text = "Kaynak Dil: Bilinmiyor";
                return;
            }

            StatusTextBlock.Text = "MyMemory ile çevriliyor...";
            TargetTextBox.Text = "";
            SourceLanguageTextBlock.Text = "Kaynak Dil: Belirtildi...";

            // API isteği URL'ini oluşturma (AUTO yerine seçilen kaynak dil kodu kullanılır)
            // Örnek: langpair=en|tr
            string route = $"langpair={sourceLanguageCode}|{targetLanguageCode}&q={Uri.EscapeDataString(textToTranslate)}";

            if (!string.IsNullOrEmpty(EmailForHigherLimit))
            {
                route += $"&de={EmailForHigherLimit}"; // E-posta ile kotayı artırma
            }

            string fullUri = MyMemory_Endpoint + route;

            using (var client = new HttpClient())
            {
                try
                {
                    // GET isteği gönderir
                    HttpResponseMessage response = await client.GetAsync(fullUri);
                    string result = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        // JSON yanıtını C# nesnesine dönüştür
                        var translationResponse = JsonConvert.DeserializeObject<MyMemoryResponse>(result);

                        if (translationResponse?.ResponseStatus == 200 && translationResponse.ResponseData?.TranslatedText != null)
                        {
                            string translatedText = translationResponse.ResponseData.TranslatedText;

                            TargetTextBox.Text = translatedText;
                            StatusTextBlock.Text = "Çeviri Başarılı (MyMemory).";

                            // Kullanıcıya seçilen kaynak dili göster
                            string sourceName = GetLanguageName(sourceLanguageCode);
                            SourceLanguageTextBlock.Text = $"Kaynak Dil: {sourceName} ({sourceLanguageCode.ToUpperInvariant()})";
                        }
                        else
                        {
                            // API başarılı yanıt dönse bile çeviri başarısız olabilir (kota, geçersiz dil vb.)
                            TargetTextBox.Text = $"API Uyarısı: {translationResponse?.ResponseStatus}. Mesaj: {translationResponse?.ResponseDetails}";
                            StatusTextBlock.Text = "MyMemory Uyarısı.";
                            SourceLanguageTextBlock.Text = "Kaynak Dil: Hata (API)";
                        }
                    }
                    else
                    {
                        TargetTextBox.Text = $"HTTP Hata Kodu: {(int)response.StatusCode}";
                        StatusTextBlock.Text = "Bağlantı Hatası Oluştu.";
                        SourceLanguageTextBlock.Text = "Kaynak Dil: Hata";
                    }
                }
                catch (HttpRequestException)
                {
                    TargetTextBox.Text = "Bağlantı Hatası: İnternet bağlantınızı kontrol edin.";
                    StatusTextBlock.Text = "Ağ bağlantı hatası.";
                    SourceLanguageTextBlock.Text = "Kaynak Dil: Hata";
                }
                catch (Exception ex)
                {
                    TargetTextBox.Text = $"Beklenmedik Hata: {ex.Message}";
                    StatusTextBlock.Text = "Genel Hata.";
                    SourceLanguageTextBlock.Text = "Kaynak Dil: Hata";
                }
            }
        }
    }

    // MyMemory API yanıtını temsil eden C# sınıfları (Bunlar aynı kalır)
    public class ResponseData
    {
        [JsonProperty("translatedText")]
        public string TranslatedText { get; set; }

        [JsonProperty("detectedSourceLanguage")]
        public string DetectedSourceLanguage { get; set; }
    }

    public class MyMemoryResponse
    {
        [JsonProperty("responseData")]
        public ResponseData ResponseData { get; set; }

        [JsonProperty("responseStatus")]
        public int ResponseStatus { get; set; }

        [JsonProperty("responseDetails")]
        public string ResponseDetails { get; set; }
    }
}