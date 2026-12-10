using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Xml.Serialization;

namespace StickiesClone
{
    public class SyncResult
    {
        public bool Ok = false;
        public string Message = "";
        public string Detail = "";
        public MergeStats Stats = new MergeStats();

        public static SyncResult Fail(string message)
        {
            SyncResult r = new SyncResult();
            r.Message = message;
            return r;
        }
    }

    /// <summary>
    /// Somewhere a copy of notes.xml can live: a folder that is already synced by
    /// OneDrive/Dropbox/Drive (or a network share), or a WebDAV server.
    /// </summary>
    public abstract class SyncTarget
    {
        public abstract string Describe { get; }
        public abstract bool Exists();
        public abstract byte[] Download();
        public abstract void Upload(byte[] data);
        public abstract void UploadBackup(byte[] data);
        public abstract void Test();
    }

    public class FolderSyncTarget : SyncTarget
    {
        private string dir;

        public FolderSyncTarget(string dir)
        {
            this.dir = dir;
        }

        private string FilePath
        {
            get { return Path.Combine(dir, CloudSync.RemoteFileName); }
        }

        private string BackupPath
        {
            get { return Path.Combine(dir, CloudSync.RemoteBackupName); }
        }

        public override string Describe
        {
            get { return "Folder: " + dir; }
        }

        public override bool Exists()
        {
            return File.Exists(FilePath);
        }

        public override byte[] Download()
        {
            if (!File.Exists(FilePath)) return null;
            return File.ReadAllBytes(FilePath);
        }

        public override void Upload(byte[] data)
        {
            Directory.CreateDirectory(dir);
            string tmp = FilePath + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(FilePath))
            {
                try { File.Replace(tmp, FilePath, null); }
                catch
                {
                    File.Copy(tmp, FilePath, true);
                    try { File.Delete(tmp); } catch { }
                }
            }
            else
            {
                File.Move(tmp, FilePath);
            }
        }

        public override void UploadBackup(byte[] data)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(BackupPath, data);
        }

        public override void Test()
        {
            Directory.CreateDirectory(dir);
            string probe = Path.Combine(dir, ".jigudas-stickies-probe");
            File.WriteAllText(probe, "ok " + DateTime.Now.ToString("s"));
            File.Delete(probe);
        }
    }

    public class WebDavSyncTarget : SyncTarget
    {
        private string dirUrl;
        private string user;
        private string password;

        public WebDavSyncTarget(string dirUrl, string user, string password)
        {
            this.dirUrl = dirUrl.TrimEnd('/');
            this.user = user;
            this.password = password;
        }

        private string FileUrl
        {
            get { return dirUrl + "/" + CloudSync.RemoteFileName; }
        }

        private string BackupUrl
        {
            get { return dirUrl + "/" + CloudSync.RemoteBackupName; }
        }

        public override string Describe
        {
            get { return "WebDAV: " + dirUrl; }
        }

        private HttpWebRequest Request(string url, string method)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = 30000;
            req.ReadWriteTimeout = 30000;
            req.UserAgent = "JigudasStickies/1.1";
            req.PreAuthenticate = true;
            req.AllowAutoRedirect = true;
            if (!string.IsNullOrEmpty(user))
                req.Credentials = new NetworkCredential(user, password);
            return req;
        }

        public override bool Exists()
        {
            try
            {
                HttpWebRequest req = Request(FileUrl, "HEAD");
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse()) return true;
            }
            catch (WebException ex)
            {
                HttpWebResponse res = ex.Response as HttpWebResponse;
                if (res != null && res.StatusCode == HttpStatusCode.NotFound) return false;
                throw;
            }
        }

        public override byte[] Download()
        {
            try
            {
                HttpWebRequest req = Request(FileUrl, "GET");
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
                using (Stream s = res.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buffer = new byte[16384];
                    int read;
                    while ((read = s.Read(buffer, 0, buffer.Length)) > 0) ms.Write(buffer, 0, read);
                    return ms.ToArray();
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse res = ex.Response as HttpWebResponse;
                if (res != null && res.StatusCode == HttpStatusCode.NotFound) return null;
                throw new Exception(Friendly(ex));
            }
        }

        public override void Upload(byte[] data)
        {
            Put(FileUrl, data);
        }

        public override void UploadBackup(byte[] data)
        {
            try { Put(BackupUrl, data); }
            catch (Exception ex) { Log.Write("Cloud backup copy failed: " + ex.Message); }
        }

        private void Put(string url, byte[] data)
        {
            try
            {
                HttpWebRequest req = Request(url, "PUT");
                req.ContentType = "text/xml; charset=utf-8";
                req.ContentLength = data.Length;
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse()) { }
            }
            catch (WebException ex)
            {
                throw new Exception(Friendly(ex));
            }
        }

        public override void Test()
        {
            EnsureFolder();
            // A GET of a non-existent file still proves the folder answers.
            try
            {
                HttpWebRequest req = Request(dirUrl, "PROPFIND");
                req.Headers.Add("Depth", "0");
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse()) { }
            }
            catch (WebException ex)
            {
                HttpWebResponse res = ex.Response as HttpWebResponse;
                if (res != null && res.StatusCode == HttpStatusCode.NotFound)
                    throw new Exception("The folder does not exist and could not be created.");
                throw new Exception(Friendly(ex));
            }
        }

        private void EnsureFolder()
        {
            try
            {
                HttpWebRequest req = Request(dirUrl, "MKCOL");
                req.ContentLength = 0;
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse()) { }
            }
            catch (WebException ex)
            {
                HttpWebResponse res = ex.Response as HttpWebResponse;
                // 405 = already there, 301/302 handled by redirects.
                if (res != null && (res.StatusCode == HttpStatusCode.MethodNotAllowed ||
                                    res.StatusCode == HttpStatusCode.Conflict)) return;
                throw new Exception(Friendly(ex));
            }
        }

        private static string Friendly(WebException ex)
        {
            HttpWebResponse res = ex.Response as HttpWebResponse;
            if (res != null)
            {
                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return "The server rejected the user name or password (401).";
                if (res.StatusCode == HttpStatusCode.Forbidden)
                    return "The server refused access to that folder (403).";
                if (res.StatusCode == HttpStatusCode.NotFound)
                    return "The folder was not found on the server (404).";
                return string.Format("The server answered {0} ({1}).", (int)res.StatusCode, res.StatusDescription);
            }
            if (ex.Status == WebExceptionStatus.NameResolutionFailure)
                return "The server name could not be resolved.";
            if (ex.Status == WebExceptionStatus.TrustFailure)
                return "The server's HTTPS certificate was not trusted.";
            if (ex.Status == WebExceptionStatus.Timeout)
                return "The server did not answer in time.";
            return ex.Message;
        }
    }

    /// <summary>
    /// Keeps the local notes file and a cloud copy in step. Every sync merges both
    /// sides note by note, so two PCs can edit at once without losing anything.
    /// </summary>
    public class CloudSync
    {
        public const string RemoteFileName = "jigudas-stickies-notes.xml";
        public const string RemoteBackupName = "jigudas-stickies-notes.previous.xml";

        private AppSettings settings;
        private BackupService backups;

        /// <summary>Persists the live store before it is read for syncing.</summary>
        public Action EnsureSaved;

        /// <summary>Called after a merge changed the local store on disk.</summary>
        public Action AfterLocalChange;

        public CloudSync(AppSettings settings, BackupService backups)
        {
            this.settings = settings;
            this.backups = backups;
        }

        public bool IsConfigured
        {
            get { return settings.SyncMode == "folder" || settings.SyncMode == "webdav"; }
        }

        public SyncTarget CreateTarget()
        {
            if (settings.SyncMode == "folder")
            {
                string dir = (settings.SyncFolder ?? "").Trim();
                if (dir.Length == 0) throw new Exception("No sync folder has been chosen.");
                return new FolderSyncTarget(dir);
            }
            if (settings.SyncMode == "webdav")
            {
                string url = (settings.SyncUrl ?? "").Trim();
                if (url.Length == 0) throw new Exception("No WebDAV address has been entered.");
                return new WebDavSyncTarget(url, settings.SyncUser, settings.SyncPassword);
            }
            throw new Exception("Cloud sync is switched off.");
        }

        public SyncResult Test()
        {
            SyncResult r = new SyncResult();
            try
            {
                SyncTarget t = CreateTarget();
                t.Test();
                r.Ok = true;
                r.Message = "Connection OK. " + t.Describe;
            }
            catch (Exception ex)
            {
                r.Message = ex.Message;
            }
            return r;
        }

        /// <summary>Two-way sync: download, merge, save, upload.</summary>
        public SyncResult SyncNow()
        {
            SyncResult r = new SyncResult();
            try
            {
                if (EnsureSaved != null) EnsureSaved();
                SyncTarget target = CreateTarget();

                byte[] remoteBytes = target.Download();
                if (remoteBytes == null || remoteBytes.Length == 0)
                {
                    byte[] localBytes = File.ReadAllBytes(AppPaths.DataFile);
                    target.Upload(localBytes);
                    r.Ok = true;
                    r.Message = "First copy sent to the cloud.";
                    r.Detail = target.Describe;
                    Remember(r);
                    return r;
                }

                NoteStore remote = Deserialize(remoteBytes);
                if (remote == null) throw new Exception("The cloud copy could not be read.");

                if (backups != null) backups.CreateBackup(true, "presync");

                NoteStore local = NoteStore.Load(AppPaths.DataFile);
                MergeStats stats = local.Merge(remote);

                // Keep the previous cloud copy, then upload the merged one.
                target.UploadBackup(remoteBytes);

                local.Save(AppPaths.DataFile);
                byte[] merged = File.ReadAllBytes(AppPaths.DataFile);
                target.Upload(merged);

                if (AfterLocalChange != null) AfterLocalChange();

                r.Ok = true;
                r.Message = stats.Changed ? "Synced: " + stats.Summary : "Already in sync.";
                r.Stats = stats;
                r.Detail = target.Describe;
                Remember(r);
                return r;
            }
            catch (Exception ex)
            {
                Log.Write("Sync failed: " + ex.Message);
                r.Message = ex.Message;
                Remember(r);
                return r;
            }
        }

        /// <summary>Overwrites the cloud copy with this PC's notes.</summary>
        public SyncResult Push()
        {
            SyncResult r = new SyncResult();
            try
            {
                if (EnsureSaved != null) EnsureSaved();
                SyncTarget target = CreateTarget();

                byte[] previous = target.Download();
                if (previous != null && previous.Length > 0) target.UploadBackup(previous);

                target.Upload(File.ReadAllBytes(AppPaths.DataFile));
                r.Ok = true;
                r.Message = "This PC's notes were sent to the cloud.";
                r.Detail = target.Describe;
                Remember(r);
            }
            catch (Exception ex)
            {
                r.Message = ex.Message;
                Remember(r);
            }
            return r;
        }

        /// <summary>Replaces this PC's notes with the cloud copy.</summary>
        public SyncResult Pull()
        {
            SyncResult r = new SyncResult();
            try
            {
                SyncTarget target = CreateTarget();
                byte[] remoteBytes = target.Download();
                if (remoteBytes == null || remoteBytes.Length == 0)
                    throw new Exception("There is no copy in the cloud yet.");

                NoteStore remote = Deserialize(remoteBytes);
                if (remote == null) throw new Exception("The cloud copy could not be read.");

                if (backups != null) backups.CreateBackup(true, "presync");
                remote.Save(AppPaths.DataFile);
                if (AfterLocalChange != null) AfterLocalChange();

                r.Ok = true;
                r.Message = "Notes replaced with the cloud copy (" + remote.Notes.Count + " notes).";
                r.Detail = target.Describe;
                Remember(r);
            }
            catch (Exception ex)
            {
                r.Message = ex.Message;
                Remember(r);
            }
            return r;
        }

        private static NoteStore Deserialize(byte[] data)
        {
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(NoteStore));
                using (MemoryStream ms = new MemoryStream(data))
                {
                    return (NoteStore)ser.Deserialize(ms);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Cloud copy is not valid notes XML: " + ex.Message);
                return null;
            }
        }

        private void Remember(SyncResult r)
        {
            settings.SyncLastRun = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            settings.SyncLastResult = (r.Ok ? "OK: " : "Failed: ") + r.Message;
        }
    }
}
