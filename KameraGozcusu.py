import easyocr
import re
import sys
import warnings
import cv2
import numpy as np

warnings.filterwarnings("ignore")

if len(sys.argv) < 2:
    print("HATA: Resim yolu belirtilmedi.")
    sys.exit(1)

resim_yolu = sys.argv[1]

# OCR Motorunu sadece Büyük Harf ve Rakamlara odaklanacak şekilde sınırlıyoruz (Hızı ve doğruluğu uçurur)
reader = easyocr.Reader(['tr', 'en'], gpu=False, verbose=False)

def plaka_gecerli_mi(text):
    # Boşlukları, çizgileri temizle ve büyük harfe çevir
    temiz_metin = text.replace(" ", "").replace("-", "").upper()
    
    # Sadece harf ve rakamları bırak
    sadece_harf_rakam = re.sub(r'[^A-Z0-9]', '', temiz_metin)
    
    # Sıklıkla yapılan OCR karakter düzeltmeleri
    # Eğer plaka 9 karakter çıkıyorsa ve TR mavi şeridi yüzünden başta '2' veya '1' kalıyorsa temizle
    if len(sadece_harf_rakam) > 8:
        if sadece_harf_rakam.startswith("234"): # '234 KY...' gibi okuduysa baştaki 2'yi sil
            sadece_harf_rakam = sadece_harf_rakam[1:]
        elif sadece_harf_rakam.startswith("134"):
            sadece_harf_rakam = sadece_harf_rakam[1:]

    # Türkiye plaka standartları regex kontrolü (Örn: 34KY0765)
    # (01-81 arası il kodu + en az 1 harf + en az 2 rakam)
    if re.match(r'^(0[1-9]|[1-7][0-9]|8[0-1])[A-Z]{1,3}\d{2,4}$', sadece_harf_rakam):
        return sadece_harf_rakam
        
    return None
# Resmi oku
img = cv2.imread(resim_yolu)
if img is None:
    print("HATA: Resim bulunamadi veya bozuk.")
    sys.exit(1)

# =========================================================================
# SÜPER GÖRÜNTÜ İYİLEŞTİRME (PLAKA BELİRGİNLEŞTİRME ADIMLARI)
# =========================================================================
# 1. Resmi 3 kat büyüterek pikselleri genişletiyoruz
img_large = cv2.resize(img, None, fx=3, fy=3, interpolation=cv2.INTER_CUBIC)

# 2. Gri tona çevir
gray = cv2.cvtColor(img_large, cv2.COLOR_BGR2GRAY)

# 3. Bilateral Filtre: Gürültüyü silerken plaka harflerinin kenarlarını keskin tutar
filtered = cv2.bilateralFilter(gray, 11, 17, 17)

# 4. Keskinleştirme (Sharpening) maskesi uygulayarak harfleri koyulaştırıyoruz
kernel = np.array([[0, -1, 0], [-1, 5, -1], [0, -1, 0]])
sharpened = cv2.filter2D(filtered, -1, kernel)

# Yapay zekaya hem orijinal gri tonu hem de keskinleştirilmiş tonu aratarak şansı ikiye katlıyoruz
sonuclar = reader.readtext(sharpened, detail=0) + reader.readtext(gray, detail=0)

bulunan_plaka = ""
okunan_tum_metinler = []

for metin in sonuclar:
    okunan_tum_metinler.append(metin)
    temiz_plaka = plaka_gecerli_mi(metin)
    if temiz_plaka:
        bulunan_plaka = temiz_plaka
        break

if bulunan_plaka:
    print(f"BULUNDU:{bulunan_plaka}")
else:
    print("BULUNAMADI")
    # Teşhis için okunan ham değerleri C#'a pasla
    print("AI_GORDUGU:" + " | ".join(set(okunan_tum_metinler)))