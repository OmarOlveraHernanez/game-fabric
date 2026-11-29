using System;
using System.Collections.Generic;
using System.Linq;
using Tacos.Ads;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Tacos.Store
{
    /// <summary>
    /// "Quitar anuncios" con Unity IAP 5 (Google Play Billing). Producto no consumible: quitar_anuncios.
    /// Va en su propio ensamblado para que el juego (Tacos) no dependa del paquete de compras:
    /// al cargar se registra como la tienda de RemoveAdsStore.
    /// Google recuerda la compra en la cuenta del jugador: al abrir el juego se piden sus compras y si ya la tenia
    /// (otro telefono, reinstalo) se vuelve a activar sola, sin boton de "Restaurar".
    /// </summary>
    public sealed class IapRemoveAdsStore : IRemoveAdsStore
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => RemoveAdsStore.Factory = () => new IapRemoveAdsStore();

        StoreController _store;
        Product _product;
        Action _onOwned;
        Action<bool> _buyDone;
        bool _owned;

        public bool Ready => _product != null && _product.availableToPurchase && !_owned;
        public string Price => _product?.metadata?.localizedPriceString ?? "";

        public async void Init(Action onOwned)
        {
            _onOwned = onOwned;
            MainThread.Init();
            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnProductsFetched += products => OnMain(() =>
                {
                    _product = products.FirstOrDefault(p => p.definition != null && p.definition.id == RemoveAdsStore.ProductId);
                    _store.FetchPurchases(); // ya la habia comprado?
                });
                _store.OnProductsFetchFailed += f => Debug.LogWarning($"[Tienda] No se pudo leer el producto: {f.FailureReason}");
                _store.OnPurchasesFetched += orders => OnMain(() =>
                {
                    foreach (var o in orders.ConfirmedOrders) if (IsRemoveAds(o)) Own();
                    foreach (var o in orders.PendingOrders) if (IsRemoveAds(o)) _store.ConfirmPurchase(o);
                });
                _store.OnPurchasesFetchFailed += f => Debug.LogWarning($"[Tienda] No se pudieron leer las compras: {f.FailureReason}");
                // Pago hecho: se confirma (si no, Google lo reembolsa a los 3 dias) y despues llega OnPurchaseConfirmed
                _store.OnPurchasePending += o => OnMain(() => { if (IsRemoveAds(o)) _store.ConfirmPurchase(o); });
                _store.OnPurchaseConfirmed += o => OnMain(() => { if (IsRemoveAds(o)) Own(); });
                _store.OnPurchaseFailed += o => OnMain(() =>
                {
                    if (!IsRemoveAds(o)) return;
                    Debug.Log($"[Tienda] Compra no completada: {o.FailureReason} {o.Details}");
                    Finish(false);
                });
                // Pago pendiente (por ejemplo en efectivo en una tienda): se activa cuando Google lo confirme
                _store.OnPurchaseDeferred += o => OnMain(() => { if (IsRemoveAds(o)) Finish(false); });

                await _store.Connect();
                _store.FetchProducts(new List<ProductDefinition> { new ProductDefinition(RemoveAdsStore.ProductId, ProductType.NonConsumable) });
            }
            catch (Exception e)
            {
                // Sin Google Play (editor, sin red, sin cuenta): el boton simplemente no aparece
                Debug.LogWarning($"[Tienda] No se conecto la tienda: {e.Message}");
            }
        }

        public void Buy(Action<bool> done)
        {
            if (!Ready) { done?.Invoke(false); return; }
            _buyDone = done;
            _store.PurchaseProduct(_product);
        }

        static bool IsRemoveAds(Order o) =>
            o?.CartOrdered?.Items()?.Any(i => i?.Product?.definition != null && i.Product.definition.id == RemoveAdsStore.ProductId) == true;

        void Own()
        {
            if (!_owned)
            {
                _owned = true;
                _onOwned?.Invoke();
            }
            Finish(true);
        }

        void Finish(bool ok)
        {
            var d = _buyDone;
            _buyDone = null;
            d?.Invoke(ok);
        }

        static void OnMain(Action a) => MainThread.Run(a);
    }
}
