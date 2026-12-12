namespace Trade.It
{
    internal sealed partial class TradingChartControl
    {
        internal ChartIndicatorTemplateDocument CreateIndicatorTemplateDocument(string name)
        {
            return new ChartIndicatorTemplateDocument
            {
                Name = name,
                SavedAt = DateTime.Now,
                Indicators = indicators.Select(x => x.Clone()).ToList(),
                VolumePanelVisible = volumePanelVisible,
                LowerPanelsHidden = lowerPanelsHidden,
                VolumePanelRatio = volumePanelRatio,
                RsiPanelRatio = rsiPanelRatio,
                MacdPanelRatio = macdPanelRatio,
                AwesomeOscillatorPanelRatio = awesomeOscillatorPanelRatio,
                StochasticPanelRatio = stochasticPanelRatio,
                StochasticRsiPanelRatio = stochasticRsiPanelRatio,
                AtrPanelRatio = atrPanelRatio,
                AdxPanelRatio = adxPanelRatio,
                ObvPanelRatio = obvPanelRatio
            };
        }

        internal List<string> ApplyIndicatorTemplate(ChartIndicatorTemplateDocument template)
        {
            var skipped = new List<string>();
            var accepted = new List<ChartIndicator>();

            foreach (var source in template.Indicators ?? new List<ChartIndicator>())
            {
                try
                {
                    if (!TryValidateTemplateIndicator(source, out var reason))
                    {
                        skipped.Add($"{GetTemplateIndicatorName(source)}: {reason}");
                        continue;
                    }

                    accepted.Add(source.Clone());
                }
                catch (Exception ex)
                {
                    skipped.Add($"{GetTemplateIndicatorName(source)}: خطا در بررسی سازگاری ({ex.Message})");
                }
            }

            var hasVolumeData = points.Any(p => p.Volume > 0);
            var restoreVolumePanel = template.VolumePanelVisible && hasVolumeData;
            if (template.VolumePanelVisible && !hasVolumeData)
                skipped.Add("پنل حجم: داده حجم در چارت مقصد موجود نیست.");

            // ابتدا همه موارد سازگار بررسی می‌شوند؛ سپس یک‌بار وضعیت اندیکاتورها
            // جایگزین می‌شود تا خطای یک مورد، چارت را در وضعیت نیمه‌اعمال‌شده رها نکند.
            indicators.Clear();
            indicators.AddRange(accepted);
            selectedIndicatorIndex = -1;

            volumePanelVisible = restoreVolumePanel;
            lowerPanelsHidden = template.LowerPanelsHidden;
            volumePanelRatio = Math.Clamp(template.VolumePanelRatio, 0.10, 0.45);
            rsiPanelRatio = Math.Clamp(template.RsiPanelRatio, 0.06, 0.45);
            macdPanelRatio = Math.Clamp(template.MacdPanelRatio, 0.06, 0.45);
            awesomeOscillatorPanelRatio = Math.Clamp(template.AwesomeOscillatorPanelRatio, 0.06, 0.45);
            stochasticPanelRatio = Math.Clamp(template.StochasticPanelRatio, 0.06, 0.45);
            stochasticRsiPanelRatio = Math.Clamp(template.StochasticRsiPanelRatio, 0.06, 0.45);
            atrPanelRatio = Math.Clamp(template.AtrPanelRatio, 0.06, 0.45);
            adxPanelRatio = Math.Clamp(template.AdxPanelRatio, 0.06, 0.45);
            obvPanelRatio = Math.Clamp(template.ObvPanelRatio, 0.06, 0.45);

            InvalidateIchimokuCache();
            InvalidateMacdCache();
            InvalidateAwesomeOscillatorCache();
            InvalidateStochasticCache();
            InvalidateStochasticRsiCache();
            InvalidateAtrCache();
            InvalidateAdxCache();
            InvalidateBollingerCache();
            InvalidateObvCache();
            InvalidateVwapCache();

            SyncPriceIndicatorButtons();
            Invalidate();
            AnalysisChanged?.Invoke(this, EventArgs.Empty);
            return skipped;
        }

        private bool TryValidateTemplateIndicator(ChartIndicator indicator, out string reason)
        {
            reason = string.Empty;
            if (indicator == null)
            {
                reason = "مشخصات اندیکاتور معتبر نیست.";
                return false;
            }

            var count = points.Count;
            var requiredBars = 2;

            switch (indicator.Type)
            {
                case ChartIndicatorType.MovingAverage:
                case ChartIndicatorType.ExponentialMovingAverage:
                case ChartIndicatorType.BollingerBands:
                case ChartIndicatorType.DonchianChannel:
                    requiredBars = Math.Max(2, indicator.Period);
                    break;

                case ChartIndicatorType.RelativeStrengthIndex:
                    requiredBars = Math.Max(2, indicator.Period + 1);
                    break;

                case ChartIndicatorType.MovingAverageConvergenceDivergence:
                    requiredBars = Math.Max(indicator.MacdFastPeriod, indicator.MacdSlowPeriod) +
                                   Math.Max(1, indicator.MacdSignalPeriod);
                    break;

                case ChartIndicatorType.Stochastic:
                    requiredBars = Math.Max(2, indicator.Period) +
                                   Math.Max(1, indicator.StochasticKPeriod) +
                                   Math.Max(1, indicator.StochasticDPeriod) - 2;
                    break;

                case ChartIndicatorType.StochasticRelativeStrengthIndex:
                    requiredBars = Math.Max(2, indicator.StochasticRsiRsiPeriod) +
                                   Math.Max(2, indicator.StochasticRsiPeriod) +
                                   Math.Max(1, indicator.StochasticRsiKPeriod) +
                                   Math.Max(1, indicator.StochasticRsiDPeriod) - 3;
                    break;

                case ChartIndicatorType.AverageTrueRange:
                case ChartIndicatorType.AverageDirectionalIndex:
                    requiredBars = Math.Max(2, indicator.Period + 1);
                    break;

                case ChartIndicatorType.AwesomeOscillator:
                    requiredBars = Math.Max(indicator.AwesomeOscillatorFastPeriod,
                                             indicator.AwesomeOscillatorSlowPeriod);
                    break;

                case ChartIndicatorType.Ichimoku:
                    requiredBars = Math.Max(indicator.IchimokuTenkanPeriod,
                                    Math.Max(indicator.IchimokuKijunPeriod, indicator.IchimokuSpanBPeriod));
                    break;

                case ChartIndicatorType.OnBalanceVolume:
                case ChartIndicatorType.VolumeWeightedAveragePrice:
                    if (!points.Any(p => p.Volume > 0))
                    {
                        reason = "این اندیکاتور به داده حجم نیاز دارد و چارت مقصد فاقد داده حجم است.";
                        return false;
                    }
                    requiredBars = 2;
                    break;

                default:
                    reason = "نوع اندیکاتور در این نسخه پشتیبانی نمی‌شود.";
                    return false;
            }

            if (requiredBars <= 0 || count < requiredBars)
            {
                reason = $"تعداد کندل کافی نیست (حداقل {requiredBars} کندل لازم است؛ موجود: {count}).";
                return false;
            }

            return true;
        }

        private static string GetTemplateIndicatorName(ChartIndicator indicator)
        {
            if (indicator == null)
                return "اندیکاتور ناشناخته";

            return indicator.Type switch
            {
                ChartIndicatorType.MovingAverage => $"MA({indicator.Period})",
                ChartIndicatorType.ExponentialMovingAverage => $"EMA({indicator.Period})",
                ChartIndicatorType.Ichimoku => "Ichimoku",
                ChartIndicatorType.RelativeStrengthIndex => $"RSI({indicator.Period})",
                ChartIndicatorType.MovingAverageConvergenceDivergence => "MACD",
                ChartIndicatorType.Stochastic => "Stochastic",
                ChartIndicatorType.StochasticRelativeStrengthIndex => "Stochastic RSI",
                ChartIndicatorType.AverageTrueRange => $"ATR({indicator.Period})",
                ChartIndicatorType.AverageDirectionalIndex => $"ADX({indicator.Period})",
                ChartIndicatorType.BollingerBands => $"Bollinger Bands({indicator.Period})",
                ChartIndicatorType.OnBalanceVolume => "OBV",
                ChartIndicatorType.VolumeWeightedAveragePrice => "VWAP",
                ChartIndicatorType.DonchianChannel => $"Donchian({indicator.Period})",
                ChartIndicatorType.AwesomeOscillator => "Awesome Oscillator",
                _ => indicator.Type.ToString()
            };
        }
    }
}