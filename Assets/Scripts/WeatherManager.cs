using UnityEngine;
using TMPro;

public class WeatherManager : MonoBehaviour
{
    private GameObject getWeather;
    private GetWeatherData weatherDataComponent;
    private GameObject sun;
    private GameObject boundaryPlane;
    private Material dryMaterial, snowMaterial, movingGrassMaterial;
    private ParticleSystem rainSystem, snowSystem, cloudSystem;
    private float surfaceCompensation;
    public TMP_Text textLocation, textTemperature, textWindSpeed;

    void Start()
    {
        GameObject rainObject = GameObject.FindGameObjectWithTag("RainSystem");
        rainSystem = rainObject.GetComponent<ParticleSystem>();
        GameObject snowObject = GameObject.FindGameObjectWithTag("SnowSystem");
        snowSystem = snowObject.GetComponent<ParticleSystem>();
        GameObject cloudObject = GameObject.FindGameObjectWithTag("CloudSystem");
        cloudSystem = cloudObject.GetComponent<ParticleSystem>();

        // als ik deze als public variabelen gebruik en deze in inspector toewijs
        // krijg ik nog steeds de foutmelding dat ze niet zijn toegewezen
        // op deze manier werkt het wel, ik veronderstel een unity 6 bug
        movingGrassMaterial = Resources.Load<Material>("WavingGrass/Materials/GrasMaterial");
        dryMaterial = Resources.Load<Material>("Stylize Snow Texture/Materials/Stylize_Grass");
        snowMaterial = Resources.Load<Material>("Stylize Snow Texture/Materials/Stylize Snow");
        boundaryPlane = GameObject.FindGameObjectWithTag("BoundaryPlane");
        // compensatie variabele berekenen (simpelweg oppervlakte ondergrond)
        surfaceCompensation = boundaryPlane.transform.localScale.x * boundaryPlane.transform.localScale.z;    
        
        getWeather = GameObject.FindGameObjectWithTag("GetWeather");
        if (getWeather != null)
        {
            weatherDataComponent = getWeather.GetComponent<GetWeatherData>();
            // Subscribe to the event
            weatherDataComponent.OnWeatherDataUpdated += UpdateWeatherInScene;
            weatherDataComponent.OnWeatherDataUpdated += UpdateHUDInScene;
        }
        else Debug.Log("No GetWeather object found.");

        sun = GameObject.FindGameObjectWithTag("SunLight");
        if (sun == null) Debug.Log("No SunLight GameObject found.");

    }

    void UpdateHUDInScene(WeatherData weatherData) {
    textLocation.text = "Location: " + weatherData.name;
    textTemperature.text = "Temperature: " + weatherData.main.temp + "°C";
    textWindSpeed.text = "Wind Speed: " + weatherData.wind.speed + " m/s";
    }

    void UpdateWeatherInScene(WeatherData weatherData)
    {
        UpdateSunPosition(weatherData);
        DetermineWeatherEffects(weatherData);
    }

    void DetermineWeatherEffects(WeatherData weatherData) {
        float windspeed = weatherData.wind.speed;
        windspeed = 30f;
        Debug.Log("Wind speed:" + windspeed);

        // wind afhandelen
        ApplyWind(windspeed);

        // regen afhandelen
        ApplyRain(weatherData.rain._1hr);

        // sneeuw afhandelen
        ApplySnow(weatherData.snow._1hr);

        // wolken afhandelen
        //if(weatherData.clouds.all == null) Debug.Log("clouds NONE");
        //Debug.Log("CLOUDS:" + weatherData.clouds.all);
        //Debug.Log("clouds???");
        //ApplyClouds(weatherData.clouds.all);
    }


    void ApplyClouds(int clouds) {
        // apply or delete particles
        ParticleSystem.EmissionModule emission = cloudSystem.emission;
        // gedeeld door 2.5f is om handmatig tot iets te komen dat OK is
        emission.rateOverTime = clouds * (surfaceCompensation/2.5f);
    }

    void ApplyWind(float windspeed) {
        // shader variabelen aanpassen van het gras material
        movingGrassMaterial.SetVector("_WindSpeed", new Vector4(windspeed, windspeed,0,0));
        movingGrassMaterial.SetFloat("_WaveSpeed", (windspeed/5) + 5f);
    }

    void ApplySnow(float oneHourSnow) {
            // surface compensation zorgt ervoor dat als de boundary plane van grootte
        // wordt gewijzigd, de emissie over de gehele oppervlakte wordt gecompenseert
        // zodat de invloed van het aanpassen van de boundary plane zijn grootte
        // minimaal/geen invloed heeft
        //oneHourSnow = 5f; // ** TEST **
        ParticleSystem.EmissionModule emission = snowSystem.emission;
        // gedeeld door 2.5f is om handmatig tot iets te komen dat OK is
        emission.rateOverTime = oneHourSnow * (surfaceCompensation/2.5f);
        Renderer objectRenderer = boundaryPlane.GetComponent<Renderer>();
        if (objectRenderer != null && snowMaterial != null && dryMaterial != null)
        {
            // vanaf een bepaalde hoeveelheid, sneeuw material toepassen op ondergrond
            if (oneHourSnow > 0.3f)
            {
                objectRenderer.material = snowMaterial;
                // snow particles comes here
            }
            else
            {
                objectRenderer.material = dryMaterial;
                // delete snow particles
            }

        }
        else Debug.Log("materials en/of objectrenderer niet OK!");
    }

    void ApplyRain(float oneHourRain) {
        // surface compensation zorgt ervoor dat als de boundary plane van grootte
        // wordt gewijzigd, de emissie over de gehele oppervlakte wordt gecompenseert
        // zodat de invloed van het aanpassen van de boundary plane zijn grootte
        // minimaal/geen invloed heeft
        //oneHourRain = 1.5f; // ** TEST **
        ParticleSystem.EmissionModule emission = rainSystem.emission;
        // gedeeld door 2.5f is om handmatig tot iets te komen dat OK is
        emission.rateOverTime = oneHourRain * (surfaceCompensation/2.5f);
    }

    void UpdateSunPosition(WeatherData weatherData)
    {
        bool night = false;
        long currentTime = GetUnixTimeNow();
        //Debug.Log("CURRENT TIME:" + currentTime);
        long sunrise = weatherData.sys.sunrise;
        long sunset = weatherData.sys.sunset;
        // soms is de data ouder dan 24u, compenseren tot het klopt
        //Debug.Log("CUR TIME - SUNRISE: " + (currentTime - sunrise));
        while (currentTime - sunrise > 86400) {
            //Debug.Log("current time -24h" + currentTime);
            currentTime -= 86400;
            //Debug.Log("new current time: " + currentTime);

        }
        if (currentTime < sunrise || currentTime > sunset)
        {
            //Debug.Log("nachtmodus");
            night = true;
        }
        // berekenen hoek
        // indien nacht is currentTime 12u verder of terug gedraaid
        // hierdoor weten we de hoek overdag, maar + 180 graden om terug 12u op te schuiven
        // aangezien +180 of -180 hetzelfde resultaat geeft enkel + gebruikt
        float dayProgress;
        if (night && currentTime < sunrise) {
            dayProgress = Mathf.InverseLerp(sunset-86400, sunrise, currentTime);            
        }
        else if (night && currentTime > sunset) {
            dayProgress = Mathf.InverseLerp(sunset, sunrise + 86400, currentTime);
        }
        else dayProgress = Mathf.InverseLerp(sunrise, sunset, currentTime);
        //Debug.Log("epoch sunrise:" + sunrise);
        //Debug.Log("epoch sunset: " + sunset);
        //Debug.Log("epoch current time: " + currentTime);
        //Debug.Log("day progress:" + dayProgress);
        float sunAngle = dayProgress * 180f;
        if (night) sunAngle += 180f;
        // zon ook wat schuin rond Y + Z axis om het wat realistischer te maken
        sun.transform.rotation = Quaternion.Euler(sunAngle, -25,25);
        //Debug.Log("Sun angle:" + sunAngle);
    }

        long GetUnixTimeNow()
        {
            // Return current time in Unix format
            return (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds;
        }

    private void OnDestroy() {
        if (weatherDataComponent != null) {
            weatherDataComponent.OnWeatherDataUpdated -= UpdateWeatherInScene;
            weatherDataComponent.OnWeatherDataUpdated -= UpdateHUDInScene;
        }
    }
}