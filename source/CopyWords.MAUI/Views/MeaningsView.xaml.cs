namespace CopyWords.MAUI.Views;

public partial class MeaningsView : ContentView
{
	public MeaningsView()
	{
		InitializeComponent();
	}

	private void OnMeaningImagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
	{
#if ANDROID
		if (e.PropertyName == nameof(Image.IsLoading) && sender is Image { IsLoading: false } image)
		{
			image.Dispatcher.Dispatch(() =>
			{
				if (image.Handler?.PlatformView is Android.Widget.ImageView { Drawable: { IntrinsicWidth: > 0, IntrinsicHeight: > 0 } drawable })
				{
					double scale = Math.Min(image.MaximumWidthRequest / drawable.IntrinsicWidth,
						image.MaximumHeightRequest / drawable.IntrinsicHeight);
					image.WidthRequest = drawable.IntrinsicWidth * scale;
					image.HeightRequest = drawable.IntrinsicHeight * scale;
				}
			});
		}
#endif
	}
}