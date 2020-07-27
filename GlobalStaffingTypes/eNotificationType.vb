Public Enum eNotificationType As Integer
    None = 0
    Payment = 1
    Income = 2
    PaymentComplete = 3
    NewEntity = 4
    MasterUserAlert = 5
    MasterUserCriticalAlert = 6
End Enum

Public Enum eNotificationMethod As Integer
    None = 0
    SMS = 1
    Email = 2
End Enum