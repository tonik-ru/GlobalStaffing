namespace SumSub.Enums
{
    public enum DocumentTypes
    {
        ID_CARD,
        PASSPORT,
        DRIVERS,
        BANK_CARD,
        UTILITY_BILL,
        BANK_STATEMENT,
        SELFIE,
        VIDEO_SELFIE,
        PROFILE_IMAGE, // 	A profile image, i.e. userpic (in this case no additional metadata should be sent)
        ID_DOC_PHOTO, // Photo from an ID doc (like a photo from a passport) (No additional metadata should be sent)
        AGREEMENT, // Agreement of some sort, e.g. for processing personal info
        CONTRACT,
        RESIDENCE_PERMIT, // Residence permit or registration document in the foreign city/country
        EMPLOYMENT_CERTIFICATE, // A document from an employer, e.g. proof that a user works there
        DRIVERS_TRANSLATION, // Translation of the driving license required in the target country
        INVESTOR_DOC, // A document from an investor, e.g. documents which disclose assets of the investor
        VEHICLE_REGISTRATION_CERTIFICATE, 
        INCOME_SOURCE, // A proof of income
        PAYMENT_METHOD, // Entity confirming payment (like bank card, crypto wallet, etc)
        OTHER // Should be used only when nothing else applies
    }
}
