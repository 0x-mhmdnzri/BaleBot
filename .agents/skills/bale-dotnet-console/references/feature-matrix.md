# Feature inventory and CLI mapping

Official source of truth (checked 2026-12-01): https://docs.bale.ai/ ; https://docs.bale.ai/miniapp ; https://docs.bale.ai/safir ; https://docs.bale.ai/markdown-formatting ; https://docs.bale.ai/links ; https://docs.bale.ai/courses . Re-fetch sections before implementation. Each row is a required coverage item. CLI names are proposed local names, not provider methods.

## Bot API operations
| API method | CLI under `bot` | Purpose / essential input |
|---|---|---|
| getMe | me | identity/token check |
| getUpdates | updates get | offset/limit/timeout per docs |
| setWebhook | webhook set | HTTPS callback configuration |
| deleteWebhook | webhook delete | remove callback |
| getWebhookInfo | webhook info | callback status |
| sendMessage | message send | chat, text, optional markup |
| forwardMessage | message forward | source chat, message, destination |
| copyMessage | message copy | copy without forward attribution |
| sendPhoto | media photo | photo source |
| sendAudio | media audio | audio source |
| sendDocument | media document | file source |
| sendVideo | media video | video source |
| sendAnimation | media animation | animation source |
| sendVoice | media voice | voice source |
| sendMediaGroup | media album | typed media list, multipart references |
| sendLocation | message location | coordinates |
| sendContact | message contact | phone/name |
| sendChatAction | chat action | supported action |
| getFile | file info | file_id, download helper separately |
| answerCallbackQuery | callback answer | query ID, optional response |
| askReview | review ask | request rating; obey eligibility |
| banChatMember | member ban | chat/user |
| unbanChatMember | member unban | chat/user |
| promoteChatMember | member promote | chat/user, permissions |
| setChatPhoto | chat photo-set | chat, multipart photo |
| leaveChat | chat leave | chat |
| getChat | chat get | chat |
| getChatAdministrators | chat admins | chat |
| getChatMembersCount | chat count | chat; exact plural spelling |
| getChatMember | member get | chat/user |
| pinChatMessage | message pin | chat/message |
| unPinChatMessage | message unpin | chat/message per docs |
| unpinAllChatMessages | message unpin-all | chat |
| setChatTitle | chat title | chat/title |
| setChatDescription | chat description | chat/description |
| deleteChatPhoto | chat photo-delete | chat |
| createChatInviteLink | invite create | chat, documented options |
| revokeChatInviteLink | invite revoke | chat/link |
| exportChatInviteLink | invite export | chat |
| createForumTopic | topic create | chat/name |
| editForumTopic | topic edit | chat/thread/name |
| deleteForumTopic | topic delete | chat/thread |
| setMyCommands | commands set | command list |
| getMyCommands | commands get | documented arguments |
| deleteMyCommands | commands delete | documented arguments |
| editMessageText | message edit-text | chat/message/text |
| editMessageCaption | message edit-caption | chat/message/caption |
| editMessageReplyMarkup | message edit-keyboard | chat/message/markup |
| deleteMessage | message delete | chat/message |
| uploadStickerFile | sticker upload | user/file |
| createNewStickerSet | sticker create-set | user/name/title/sticker list |
| addStickerToSet | sticker add | user/name/sticker |
| sendInvoice | payment invoice | recipient and invoice fields |
| createInvoiceLink | payment link | invoice fields; preserve actual result |
| answerPreCheckoutQuery | payment answer | query ID/ok/error_message |
| inquireTransaction | payment inquire | transaction_id |

Do not invent Telegram-only endpoints (e.g. sendSticker, setChatMenuButton, refund APIs) unless current Bale docs explicitly add them. For every method, derive full request and response DTO including all optional fields from its heading; above inputs are summaries, not complete schemas. `getFile` download helper must use the official documented download URL and safe filename policy.

## DTO inventory
Implement Update, WebhookInfo, User, Chat, ChatFullInfo, Message, MessageId, ForumTopic, ForumTopicCreated, MessageEntity, PhotoSize, Animation, Audio, Document, Video, Voice, Contact, Location, Invoice, File, ReplyKeyboardMarkup, KeyboardButton, InlineKeyboardMarkup, InlineKeyboardButton, ReplyKeyboardRemove, CallbackQuery, WebAppData, WebAppInfo, CopyTextButton, BotCommand, ChatMember and variants Owner/Administrator/Member/Restricted, ChatPhoto, ResponseParameters, InputMedia and variants Photo/Video/Animation/Audio/Document, InputFile, Sticker, StickerSet, LabeledPrice, PreCheckoutQuery, SuccessfulPayment, Transaction. Investigate referenced types without standalone definitions (e.g. InputSticker, invite-link return object); mark undocumented fields as opaque or blocked, do not import Telegram fields blindly.

Events: message, edited_message, callback_query, pre_checkout_query; nested message media, contacts, location, successful_payment, web_app_data, new/left members, forum topic and any other fields verified in Message. Implement typed handlers plus unknown fallback. Keyboard features: reply rows, contact/location requests, web_app, remove markup; inline URL, callback, web_app, copy text, disabled, styles primary/success/danger where documented. Validate action alternatives using each API's actual rules.

## Business API
Separate route `/business/bot{token}/{method}`. Supported method inventory: getMe, sendMessage, forwardMessage, sendPhoto, sendVideo, sendAudio, sendDocument. Expose `business` equivalents, enforce private-chat and file_id-only constraints; do not silently fall back to regular Bot API. Verify billing and quota with business panel; do not invent numeric limits.

## Safir
`POST https://safir.bale.ai/api/v3/send_message` and `POST https://safir.bale.ai/api/v3/upload_file`. CLI: safir text, media, secure-text, secure-media, otp, keyboard, template, secure-template, upload, batch (local orchestration only). Support text/file_id/copy_text/reply_markup, URL/web_app/copy_text inline actions, templates with text_fields, stable request_id. Separate result models for send and upload. Batch uses explicit recipient list, bounded concurrency, per-recipient result and consent safeguards, no invented batch endpoint.

## Mini App
Browser SDK: openLink, addToHomeScreen, checkHomeScreenStatus, requestContact, enableClosingConfirmation, disableClosingConfirmation, onEvent, offEvent, ready, expand, close, setHeaderColor, showScanQrPopup, sendData, openInvoice, askReview, readTextFromClipboard, showAlert, showPopup, showConfirm. Inspect full current WebApp table and add any additional members. Cover initData, initDataUnsafe, version, isIframe, themeParams, colorScheme, isMiniAppSupported, isClosingConfirmationEnabled, Header, BackButton, SettingsButton, HapticFeedback; enumerate exact submethods and properties from source. Events: backButtonPressed, settingsButtonPressed, contactRequested, homeScreenChecked, homeScreenAdded, homeScreenFailed, qrTextReceived, scanQrPopupClosed, invoiceClosed. Demo page must have feature detection, theme support, mobile layout and user-triggered native calls; unsupported feature visibly disabled. Provide manual setup for main app, named direct links, menu button, inline/reply launch. Include debugging instructions for Android and web, old client/payment caveats. CLI must not claim to execute JS-only features.

## Formatting and links
Fetch both dedicated pages and enumerate every supported syntax and link type in coverage. Include bold, italic, links, code blocks, mentions, hashtag, commands, checklist, user-ID links, send-command links, collapsible/short text if verified. Implement escaped text and trusted formatting separately; preview is local, not guaranteed identical to Bale renderer. Link builders: chat, invite, bot start, main/named miniapp startapp, supported mode, share, message links if documented. URL-encode parameters, never embed credentials; validate allowed destinations and treat start parameters as untrusted. Do not invent message-link structure. Tutorials are learning resources, not APIs; record relevant setup/debugging guidance.
