using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ContactsManager.Models;
using System.Collections.ObjectModel;
using System.Windows;

namespace ContactsManager.ViewModels
{
    public enum StatusType
    {
        Add, Update, Delete, Error, SearchCount, Reload
    }
    public partial class MainWindowViewModel : ObservableObject
    {
        public MainWindowViewModel()
        {
            SelectedCustomer = new Customer();
            try
            {
                using (var dbContext = new Data.AppDbContext())
                {
                    var savedCustomers = dbContext.Customers.ToList();

                    foreach (var customer in savedCustomers)
                    {
                        Customers.Add(customer);
                    }
                }
            }
            catch (Exception ex) 
            {
                StatusMessage = "فشل الاتصال بقاعدة البيانات عند تشغيل البرنامج";
                StatusColor = "#F44336";

                MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {ex.Message}"
                    , "خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- Properties ---

        [ObservableProperty]
        private ObservableCollection<Customer> _customers = new ObservableCollection<Customer>();

        [ObservableProperty]
        private Customer? _selectedCustomer = null;

        [ObservableProperty]
        private string _searchQuery = string.Empty;

        [ObservableProperty]
        private bool _isReadOnly = true;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private string _statusColor = "Transparent";

        CancellationTokenSource? cancellationToken;

        private bool CanAdd() => SelectedCustomer != null && SelectedCustomer.Id == 0;
        private bool CanSaveOrDelete() => SelectedCustomer != null && SelectedCustomer.Id > 0;



        [RelayCommand(CanExecute = nameof(CanAdd))]
        private async Task AddCustomer()
        {
            if (SelectedCustomer?.Id > 0)
            {
                MessageBox.Show("العميل موجود بالفعل", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                _ = UpdateStatus(StatusType.Error);
                return;
            }

            if (string.IsNullOrWhiteSpace(SelectedCustomer?.Name)
                || string.IsNullOrWhiteSpace(SelectedCustomer?.PhoneNumber))
            {
                MessageBox.Show("الرجاء ادخال كلا إسم العميل ورقم الهاتف"
                    , "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                _ = UpdateStatus(StatusType.Error);
                return;
            }


            if (SelectedCustomer != null && SelectedCustomer.Id == 0)
            {
                try
                {
                    using (var dbContext = new Data.AppDbContext())
                    {
                        dbContext.Customers.Add(SelectedCustomer);
                        await dbContext.SaveChangesAsync();
                    }
                    Customers.Add(SelectedCustomer);
                    //MessageBox.Show("تم اضافة العميل بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    ClearForm(); // Reset the selected customer after adding
                    _ = UpdateStatus(StatusType.Add);
                }
                catch (Exception e) 
                {
                    MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {e.Message}"
                        ,"خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
                    _ = UpdateStatus(StatusType.Error);
                }
            }

        }

        [RelayCommand(CanExecute = nameof(CanSaveOrDelete))]
        private async Task SaveCustomer()
        {
            if (SelectedCustomer != null && SelectedCustomer.Id != 0)
            {
                try
                {
                    using (var dbContext = new Data.AppDbContext())
                    {
                        dbContext.Customers.Update(SelectedCustomer);
                        await dbContext.SaveChangesAsync();
                    }
                    //MessageBox.Show("!تم حفظ العميل بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    ClearForm(); // Reset the selected customer after updating
                    _ = UpdateStatus(StatusType.Update);
                }
                catch(Exception e)
                {
                    MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {e.Message}"
                        , "خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
                    _ = UpdateStatus(StatusType.Error);
                }
            }
            else
            {
                MessageBox.Show("الرجاء تحديد العميل قبل الحفظ", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                _ = UpdateStatus(StatusType.Error);
            }
        }


        [RelayCommand(CanExecute = nameof(CanSaveOrDelete))]
        private async Task DeleteCustomer()
        {
            if (SelectedCustomer == null || SelectedCustomer.Id == 0)
            {
                MessageBox.Show("الرجاء تحديد العميل قبل الحذف", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                _ = UpdateStatus(StatusType.Error);
                return;
            }

            if (SelectedCustomer != null && MessageBox.Show("هل أنت متأكد من رغبتك في حذف هذا العميل؟", "تأكيد الحذف",
                                            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var dbContext = new Data.AppDbContext())
                    {
                        dbContext.Customers.Remove(SelectedCustomer);
                        Customers.Remove(SelectedCustomer);
                        await dbContext.SaveChangesAsync();
                        SelectedCustomer = null;
                    }
                    //MessageBox.Show("!تم حذف العميل بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    ClearForm(); // Reset the selected customer after deletion
                    _ = UpdateStatus(StatusType.Delete);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {ex.Message}"
                        , "خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
                    _ = UpdateStatus(StatusType.Error);
                }
            }
        }

        [RelayCommand]
        private void ClearForm()
        {

            SelectedCustomer = new Customer();
            IsReadOnly = false;

            // Notify commands that their CanExecute state may have changed. (wakeup call) 
            AddCustomerCommand.NotifyCanExecuteChanged();
            SaveCustomerCommand.NotifyCanExecuteChanged();
            DeleteCustomerCommand.NotifyCanExecuteChanged();
        }

        partial void OnSearchQueryChanged(string value)
        {
            try
            {
                using (var dbContext = new Data.AppDbContext())
                {
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        Customers.Clear(); //Resetting the list with each key stroke
                        var savedCustomers = dbContext.Customers.Where(cust => cust.Name.Contains(value) || cust.PhoneNumber.Contains(value)).ToList();

                        foreach (var customer in savedCustomers)
                        {
                            Customers.Add(customer);
                        }

                        _ = UpdateStatus(StatusType.SearchCount);
                    }
                    else
                    {
                        Customers.Clear();
                        var savedCustomers = dbContext.Customers.ToList();
                        foreach (var customer in savedCustomers)
                        {
                            Customers.Add(customer);
                        }
                        _ = UpdateStatus(StatusType.SearchCount);
                    }
                }
            }
            catch (Exception e)
            {
                MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {e.Message}"
                    , "خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
                _ = UpdateStatus(StatusType.Error);

            }
        }

        partial void OnSelectedCustomerChanged(Customer? oldValue, Customer? newValue)
        {
            if (oldValue != null && oldValue.Id > 0)
            {
                try
                {
                    using (var dbContext = new Data.AppDbContext())
                    {
                        var cleanCustomer = dbContext.Customers.Find(oldValue.Id);

                        if (cleanCustomer != null)
                        {
                            oldValue.Name = cleanCustomer.Name;
                            oldValue.PhoneNumber = cleanCustomer.PhoneNumber;
                            oldValue.Description = cleanCustomer.Description;
                        }
                    }
                }
                catch (Exception e)
                {
                    MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {e.Message}"
                        , "خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
                    _ = UpdateStatus(StatusType.Error);
                }
            }

            // Notify commands that their CanExecute state may have changed. (wakeup call) 
            AddCustomerCommand.NotifyCanExecuteChanged();
            SaveCustomerCommand.NotifyCanExecuteChanged();
            DeleteCustomerCommand.NotifyCanExecuteChanged();
        }

        private async Task UpdateStatus(StatusType status)
        {
                cancellationToken?.Cancel();
                cancellationToken = new CancellationTokenSource();

            switch (status)
            {
                case StatusType.Add:
                    StatusMessage = "تم الاضافة بنجاح!";
                    StatusColor = "#4CAF50";
                    break;

                case StatusType.Update:
                    StatusMessage = "تم التعديل بنجاح";
                    StatusColor = "#4CAF50";
                    break;

                case StatusType.Delete:
                    StatusMessage = "تم الحذف بنجاح";
                    StatusColor = "#4CAF50";
                    break;

                case StatusType.SearchCount:
                    StatusMessage = $"تم العثور علي {Customers.Count} نتائج";
                    StatusColor = "#4CAF50";
                    break;

                case StatusType.Error:
                    StatusMessage = "حدث خطأ ما!";
                    StatusColor = "#F44336";
                    break;

                case StatusType.Reload:
                    StatusMessage = "تم إعادة تحميل العملاء بنجاح";
                    StatusColor = "#4CAF50";
                    break;

                default:
                    StatusMessage = "حدث خطأ غير معروف";
                    StatusColor = "#F44336";
                    break;
            }

            try
            {
                await Task.Delay(4000, cancellationToken.Token); // Display the status message for 4 seconds
                                                                 // resetting the status after delay
                StatusMessage = string.Empty;
                StatusColor = "Transparent";
            }
            catch (TaskCanceledException)
            {
                // If the task was canceled, we don't need to do anything here.
            }
        }

        [RelayCommand]
        private void ReloadCustomers() 
        {
            try
            {
                Customers.Clear();
                using (var dbContext = new Data.AppDbContext()) 
                {
                    var savedCustomers = dbContext.Customers.ToList();

                    foreach (var customer in savedCustomers) 
                    {
                        Customers.Add(customer);
                    }
                }
                _ = UpdateStatus(StatusType.Reload);
            }
            catch (Exception e) 
            {
                MessageBox.Show($"حدث خطا أثناء إجراء اتصال بقاعدة البيانات \n {e.Message}"
                    , "خطأ في قاعدة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
                _ = UpdateStatus(StatusType.Error);
            }
        }

    }
}
