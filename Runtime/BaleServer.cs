using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class BaleServer : IBaleCloud, IBaleWeekly
{
    public const string NetworkError = "NETWORK_ERROR";

    private const string InitDataHeader = "X-Bale-Init-Data";
    private const long Conflict = 409;

    private readonly MonoBehaviour runner;
    private readonly BaleConfig config;
    private readonly string initData;

    public BaleServer(MonoBehaviour runner, BaleConfig config, string initData)
    {
        this.runner = runner;
        this.config = config;
        this.initData = initData;
    }

    public void StartSession(Action<BaleSession> onDone, Action<string> onError = null)
    {
        Send(UnityWebRequest.kHttpVerbPOST, "session", "{}", onDone, onError);
    }

    public void GetProducts(Action<List<BaleProduct>> onDone, Action<string> onError = null)
    {
        Send<BaleProductList>(UnityWebRequest.kHttpVerbGET, "products", null, list => onDone?.Invoke(list.products), onError);
    }

    public void CreateInvoice(string sku, Action<BaleInvoice> onDone, Action<string> onError = null)
    {
        Send(UnityWebRequest.kHttpVerbPOST, "invoice", JsonUtility.ToJson(new BaleSkuRequest { sku = sku }), onDone, onError);
    }

    public void GetPurchases(Action<List<BalePurchase>> onDone, Action<string> onError = null)
    {
        Send<BalePurchaseList>(UnityWebRequest.kHttpVerbGET, "purchases", null, list => onDone?.Invoke(list.purchases), onError);
    }

    public void Consume(string orderId, Action<BalePurchase> onDone, Action<string> onError = null)
    {
        Send(UnityWebRequest.kHttpVerbPOST, "consume", JsonUtility.ToJson(new BaleOrderRequest { orderId = orderId }), onDone, onError);
    }

    public void LoadCloudSave(Action<BaleCloudSave> onDone, Action<string> onError = null)
    {
        Send(UnityWebRequest.kHttpVerbGET, "save", null, onDone, onError);
    }

    public void WriteCloudSave(BaleCloudSave save, Action<BaleCloudSave> onDone, Action<BaleCloudSave> onConflict, Action<string> onError = null)
    {
        Send<BaleCloudSave>(UnityWebRequest.kHttpVerbPUT, "save", JsonUtility.ToJson(save),
            saved => onDone?.Invoke(new BaleCloudSave { revision = saved.revision, data = save.data }), onError,
            newer => onConflict?.Invoke(JsonUtility.FromJson<BaleCloudSave>(newer)));
    }

    public void SendScore(string board, long score, Action<BaleRank> onDone = null, Action<string> onError = null)
    {
        Send(UnityWebRequest.kHttpVerbPOST, "score", JsonUtility.ToJson(new BaleScoreRequest { board = board, score = score }), onDone, onError);
    }

    public void GetLeaderboard(string board, int limit, Action<BaleLeaderboard> onDone, Action<string> onError = null)
    {
        Send<BaleLeaderboard>(UnityWebRequest.kHttpVerbGET, $"leaderboard?board={Uri.EscapeDataString(board)}&limit={limit}", null, answer =>
        {
            if (answer.me != null && answer.me.rank == 0)
                answer.me = null;
            onDone?.Invoke(answer);
        }, onError);
    }

    public void AddWeekly(string board, int amount, string batch, Action<BaleRank> onDone = null, Action<string> onError = null)
    {
        Send(UnityWebRequest.kHttpVerbPOST, "weekly", JsonUtility.ToJson(new BaleWeeklyRequest { board = board, amount = amount, batch = batch }), onDone, onError);
    }

    public void GetWeekly(string board, int limit, Action<BaleWeekly> onDone, Action<string> onError = null)
    {
        Send<BaleWeekly>(UnityWebRequest.kHttpVerbGET, $"weekly?board={Uri.EscapeDataString(board)}&limit={limit}", null, answer =>
        {
            if (answer.me != null && answer.me.rank == 0)
                answer.me = null;
            onDone?.Invoke(answer);
        }, onError);
    }

    public void SendError(BaleError error)
    {
        Send<BaleServerError>(UnityWebRequest.kHttpVerbPOST, "error", JsonUtility.ToJson(error), null, null);
    }

    private void Send<T>(string method, string action, string body, Action<T> onDone, Action<string> onError, Action<string> onConflict = null)
    {
        runner.StartCoroutine(SendCoroutine(method, action, body, onDone, onError, onConflict));
    }

    private IEnumerator SendCoroutine<T>(string method, string action, string body, Action<T> onDone, Action<string> onError, Action<string> onConflict)
    {
        using UnityWebRequest request = new UnityWebRequest(BaleRules.GetServerUrl(config.serverUrl, config.gameId, action), method);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = config.requestTimeoutSeconds;
        request.SetRequestHeader(InitDataHeader, initData);
        if (body != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.SetRequestHeader("Content-Type", "application/json");
        }

        yield return request.SendWebRequest();

        string text = request.downloadHandler.text;
        if (request.responseCode == Conflict && onConflict != null)
        {
            onConflict(text);
            yield break;
        }

        if (request.result == UnityWebRequest.Result.Success && TryParse(text, out T answer))
        {
            onDone?.Invoke(answer);
            yield break;
        }

        string error = TryParse(text, out BaleServerError failure) && !string.IsNullOrEmpty(failure.error) ? failure.error : NetworkError;
        Debug.LogWarning($"BaleServer - {method} {action} - {request.responseCode} {error}");
        onError?.Invoke(error);
    }

    private static bool TryParse<T>(string text, out T value)
    {
        value = default;
        try
        {
            value = JsonUtility.FromJson<T>(text);
        }
        catch (ArgumentException)
        {
            return false;
        }

        return value != null;
    }
}
