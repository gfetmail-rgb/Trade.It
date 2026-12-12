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
            volumePanelRatio = ClampTemplateRatio(template.VolumePanelRatio, 0.10, 0.10);
            rsiPanelRatio = ClampTemplateRatio(template.RsiPanelRatio, 0.06, 0.10);
            macdPanelRatio = ClampTemplateRatio(template.MacdPanelRatio, 0.06, 0.10);
            awesomeOscillatorPanelRatio = ClampTemplateRatio(template.AwesomeOscillatorPanelRatio, 0.06, 0.10);
            stochasticPanelRatio = ClampTemplateRatio(template.StochasticPanelRatio, 0.06, 0.10);
            stochasticRsiPanelRatio = ClampTemplateRatio(template.StochasticRsiPanelRatio, 0.06, 0.10);
            atrPanelRatio = ClampTemplateRatio(template.AtrPanelRatio, 0.06, 0.10);
            adxPanelRatio = ClampTemplateRatio(template.AdxPanelRatio, 0.06, 0.10);
            obvPanelRatio = ClampTemplateRatio(template.ObvPanelRatio, 0.06, 0.10);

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

            bool Positive(params int[] values) => values.All(value => value > 0);
            switch (indicator.Type)
            {
                case ChartIndicatorType.MovingAverage:
                case ChartIndicatorType.ExponentialMovingAverage:
                case ChartIndicatorType.BollingerBands:
                case ChartIndicatorType.DonchianChannel:
                    if (!Positive(indicator.Period) ||
                        (indicator.Type == ChartIndicatorType.BollingerBands &&
                         (!double.IsFinite(indicator.BollingerStdDev) || indicator.BollingerStdDev <= 0)))
                    {
                        reason = "پارامترهای دوره یا انحراف معیار معتبر نیستند.";
                        return false;
                    }
                    requiredBars = Math.Max(2, indicator.Period);
                    break;

                case ChartIndicatorType.RelativeStrengthIndex:
                    if (!Positive(indicator.Period))
                    {
                        reason = "دوره RSI معتبر نیست.";
                        return false;
                    }
                    requiredBars = Math.Max(2, indicator.Period + 1);
                    break;

                case ChartIndicatorType.MovingAverageConvergenceDivergence:
                    if (!Positive(indicator.MacdFastPeriod, indicator.MacdSlowPeriod, indicator.MacdSignalPeriod))
                    {
                        reason = "پارامترهای MACD معتبر نیستند.";
                        return false;
                    }
                    requiredBars = Math.Max(indicator.MacdFastPeriod, indicator.MacdSlowPeriod) +
                                   indicator.MacdSignalPeriod;
                    break;

                case ChartIndicatorType.Stochastic:
                    if (!Positive(indicator.Period, indicator.StochasticKPeriod, indicator.StochasticDPeriod))
                    {
                        reason = "پارامترهای Stochastic معتبر نیستند.";
                        return false;
                    }
                    requiredBars = indicator.Period + indicator.StochasticKPeriod + indicator.StochasticDPeriod - 2;
                    break;

                case ChartIndicatorType.StochasticRelativeStrengthIndex:
                    if (!Positive(indicator.StochasticRsiRsiPeriod, indicator.StochasticRsiPeriod,
                                  indicator.StochasticRsiKPeriod, indicator.StochasticRsiDPeriod))
                    {
                        reason = "پارامترهای Stochastic RSI معتبر نیستند.";
                        return false;
                    }
                    requiredBars = indicator.StochasticRsiRsiPeriod + indicator.StochasticRsiPeriod +
                                   indicator.StochasticRsiKPeriod + indicator.StochasticRsiDPeriod - 3;
                    break;

                case ChartIndicatorType.AverageTrueRange:
                case ChartIndicatorType.AverageDirectionalIndex:
                    if (!Positive(indicator.Period))
                    {
                        reason = "دوره اندیکاتور معتبر نیست.";
                        return false;
                    }
                    requiredBars = Math.Max(2, indicator.Period + 1);
                    break;

                case ChartIndicatorType.AwesomeOscillator:
                    if (!Positive(indicator.AwesomeOscillatorFastPeriod, indicator.AwesomeOscillatorSlowPeriod))
                    {
                        reason = "پارامترهای Awesome Oscillator معتبر نیستند.";
                        return false;
                    }
                    requiredBars = Math.Max(indicator.AwesomeOscillatorFastPeriod,
                                             indicator.AwesomeOscillatorSlowPeriod);
                    break;

                case ChartIndicatorType.Ichimoku:
                    if (!Positive(indicator.IchimokuTenkanPeriod, indicator.IchimokuKijunPeriod,
                                  indicator.IchimokuSpanBPeriod, indicator.IchimokuDisplacement))
                    {
                        reason = "پارامترهای ایچیموکو معتبر نیستند.";
                        return false;
                    }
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

        private static double ClampTemplateRatio(double value, double minimum, double fallback) =>
            Math.Clamp(double.IsFinite(value) ? value : fallback, minimum, 0.45);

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