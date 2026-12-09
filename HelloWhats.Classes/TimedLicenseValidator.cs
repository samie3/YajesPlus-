#define DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace HelloWhats.Classes;

public class TimedLicenseValidator
{
	private static TimedLicenseValidator _instance;

	private static readonly object _lock = new object();

	private const int VALIDATION_HOURS = 6;

	private bool _testMode;

	private int _testMinutes;

	private Timer _validationTimer;

	private bool _isValidating;

	private DateTime _lastValidation;

	public static TimedLicenseValidator Instance
	{
		get
		{
			if (_instance == null)
			{
				lock (_lock)
				{
					if (_instance == null)
					{
						_instance = new TimedLicenseValidator();
					}
				}
			}
			return _instance;
		}
	}

	public event EventHandler<LicenseValidationEventArgs> LicenseValidationRequired;

	public event EventHandler<LicenseValidationEventArgs> LicenseValidated;

	public event EventHandler<LicenseValidationEventArgs> LicenseInvalid;

	private TimedLicenseValidator()
	{
		_testMode = false;
		_lastValidation = DateTime.Now;
		InitializeTimer();
	}

	private void InitializeTimer()
	{
		_validationTimer = new Timer();
		_validationTimer.Tick += OnValidationTimerTick;
		UpdateTimerInterval();
		_validationTimer.Start();
	}

	private void UpdateTimerInterval()
	{
		if (_testMode)
		{
			_validationTimer.Interval = _testMinutes * 60 * 1000;
		}
		else
		{
			_validationTimer.Interval = 21600000;
		}
	}

	public void SetTestMode(int minutes)
	{
		if (minutes <= 0)
		{
			throw new ArgumentException("Minutos deve ser maior que zero");
		}
		_testMode = true;
		_testMinutes = minutes;
		UpdateTimerInterval();
		Debug.WriteLine($"⚠\ufe0f MODO DE TESTE ATIVADO: Verificação a cada {minutes} minutos");
	}

	public void DisableTestMode()
	{
		_testMode = false;
		UpdateTimerInterval();
		Debug.WriteLine("✅ Modo de teste desativado - Verificação a cada 6 horas");
	}

	private void OnValidationTimerTick(object sender, EventArgs e)
	{
		if (!_isValidating)
		{
			PerformPeriodicValidation();
		}
	}

	private void PerformPeriodicValidation()
	{
		_isValidating = true;
		try
		{
			TimeSpan timeSinceLastValidation = DateTime.Now - _lastValidation;
			this.LicenseValidationRequired?.Invoke(this, new LicenseValidationEventArgs
			{
				TimeSinceLastValidation = timeSinceLastValidation,
				ValidationTime = DateTime.Now
			});
			Debug.WriteLine($"\ud83d\udd0d Validando licença... (Última validação: {timeSinceLastValidation.TotalMinutes:F1} minutos atrás)");
			if (ValidateLicense())
			{
				_lastValidation = DateTime.Now;
				this.LicenseValidated?.Invoke(this, new LicenseValidationEventArgs
				{
					TimeSinceLastValidation = timeSinceLastValidation,
					ValidationTime = DateTime.Now,
					IsValid = true
				});
				Debug.WriteLine("✅ Licença válida - Próxima verificação em " + GetIntervalInfo());
			}
			else
			{
				this.LicenseInvalid?.Invoke(this, new LicenseValidationEventArgs
				{
					TimeSinceLastValidation = timeSinceLastValidation,
					ValidationTime = DateTime.Now,
					IsValid = false
				});
				Debug.WriteLine("❌ Licença inválida - Reiniciando aplicação");
				_validationTimer.Stop();
				ShowModernLicenseExpiredDialog();
			}
		}
		catch (Exception ex)
		{
			Debug.WriteLine("⚠\ufe0f Erro na validação periódica: " + ex.Message);
			_validationTimer.Stop();
			ShowModernLicenseExpiredDialog();
		}
		finally
		{
			_isValidating = false;
		}
	}

	private bool ValidateLicense()
	{
		try
		{
			bool result = false;
			string empty = string.Empty;
			foreach (KeyValuePair<object, object> item in LicenseControl.CheckLicenseFile())
			{
				if (item.Key.ToString().Equals("LicencaValida"))
				{
					result = true;
					empty = (string)item.Value;
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Debug.WriteLine("Erro na validação: " + ex.Message);
			return false;
		}
	}

	private void ShowModernLicenseExpiredDialog()
	{
		using ModernLicenseDialog modernLicenseDialog = new ModernLicenseDialog();
		modernLicenseDialog.ShowDialog();
		RestartApplication();
	}

	private void RestartApplication()
	{
		try
		{
			string executablePath = Application.ExecutablePath;
			Process.Start(executablePath);
			Environment.Exit(0);
		}
		catch (Exception ex)
		{
			Debug.WriteLine("Erro ao reiniciar aplicação: " + ex.Message);
			Environment.Exit(0);
		}
	}

	public void ForceValidation()
	{
		if (!_isValidating)
		{
			PerformPeriodicValidation();
		}
	}

	public TimeSpan GetTimeSinceLastValidation()
	{
		return DateTime.Now - _lastValidation;
	}

	public TimeSpan GetTimeUntilNextValidation()
	{
		TimeSpan timeSpan = (_testMode ? TimeSpan.FromMinutes(_testMinutes) : TimeSpan.FromHours(6.0));
		TimeSpan timeSpan2 = DateTime.Now - _lastValidation;
		TimeSpan timeSpan3 = timeSpan - timeSpan2;
		if (!(timeSpan3 > TimeSpan.Zero))
		{
			return TimeSpan.Zero;
		}
		return timeSpan3;
	}

	public bool IsTestMode()
	{
		return _testMode;
	}

	public string GetIntervalInfo()
	{
		if (_testMode)
		{
			return $"{_testMinutes} minuto(s)";
		}
		return $"{6} hora(s)";
	}

	public int GetValidationHours()
	{
		return 6;
	}

	public void StopValidation()
	{
		_validationTimer?.Stop();
	}

	public void StartValidation()
	{
		_validationTimer?.Start();
	}
}
